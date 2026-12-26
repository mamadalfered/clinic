#Requires -RunAsAdministrator
<#
.SYNOPSIS
  Install Windows DNS Server and create the authoritative zone for ifarmplus.ir.

.DESCRIPTION
  Intended to run once after the pending Windows reboot that is required by
  the IIS role installation. It installs the DNS role if needed, creates the
  primary zone, A/NS records, forwarders and firewall rules, then removes the
  startup task that launched it.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\deploy\setup-dns.ps1
#>
[CmdletBinding()]
param(
    [string]$Domain = "ifarmplus.ir",
    [string]$ServerIP = "185.81.97.154",
    [string]$PrimaryNS = "ns1.ifarmplus.ir",
    [string]$SecondaryNS = "ns2.ifarmplus.ir",
    [string[]]$Forwarders = @("8.8.8.8", "1.1.1.1"),
    [string]$LogPath = "C:\inetpub\ifarm\dns-setup.log",
    [switch]$KeepTask
)

$ErrorActionPreference = "Stop"

function Log([string]$Message) {
    $line = "[{0}] {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $Message
    Write-Host $line
    Add-Content -Path $LogPath -Value $line -Encoding UTF8
}

New-Item -ItemType Directory -Force -Path (Split-Path -Parent $LogPath) | Out-Null
Log "DNS setup started for $Domain -> $ServerIP"

# After a reboot, servicing may still be finishing. Wait until feature
# enumeration works (max 10 minutes).
$ready = $false
for ($i = 0; $i -lt 20; $i++) {
    try {
        Get-WindowsFeature -Name DNS | Out-Null
        $ready = $true
        break
    }
    catch {
        Log "Windows feature provider not ready yet (attempt $($i + 1)/20): $($_.Exception.Message)"
        Start-Sleep -Seconds 30
    }
}
if (-not $ready) { throw "Windows feature provider did not become ready." }

$feature = Get-WindowsFeature -Name DNS
if (-not $feature.Installed) {
    Log "Installing DNS Server role..."
    $result = Install-WindowsFeature -Name DNS -IncludeManagementTools
    Log "Install result: Success=$($result.Success) RestartNeeded=$($result.RestartNeeded)"
    if (-not $result.Success) { throw "DNS role installation failed." }
    if ($result.RestartNeeded) {
        Log "DNS role needs another reboot; zone will be configured after that."
        return
    }
}

Import-Module DnsServer -ErrorAction Stop
Set-Service -Name DNS -StartupType Automatic
if ((Get-Service DNS).Status -ne "Running") { Start-Service DNS }
Log "DNS service is running."

try {
    Set-DnsServerForwarder -IPAddress $Forwarders -ErrorAction Stop
    Log "Forwarders set: $($Forwarders -join ', ')"
}
catch {
    Log "WARN: could not set forwarders: $($_.Exception.Message)"
}

# Authoritative-only server: do not run an open resolver on the public IP.
try {
    Set-DnsServerRecursion -Enable $false -ErrorAction Stop
    Log "Recursion disabled (authoritative-only)."
}
catch {
    Log "WARN: could not disable recursion: $($_.Exception.Message)"
}

if (-not (Get-DnsServerZone -Name $Domain -ErrorAction SilentlyContinue)) {
    Add-DnsServerPrimaryZone -Name $Domain -ZoneFile "$Domain.dns" -DynamicUpdate None -ErrorAction Stop
    Log "Created primary zone $Domain"
}
else {
    Log "Zone $Domain already exists."
}

try {
    Set-DnsServerPrimaryZone -Name $Domain -SecureSecondaries NoTransfer -ErrorAction Stop
    Log "Zone transfers disabled."
}
catch {
    Log "WARN: could not disable zone transfers: $($_.Exception.Message)"
}

function Ensure-A([string]$Name, [string]$IP) {
    $existing = Get-DnsServerResourceRecord -ZoneName $Domain -Name $Name -RRType A -ErrorAction SilentlyContinue
    if (-not $existing) {
        Add-DnsServerResourceRecordA -ZoneName $Domain -Name $Name -IPv4Address $IP -TimeToLive 00:05:00 -ErrorAction Stop
        Log "A $Name -> $IP"
    }
    else {
        Log "A $Name already exists."
    }
}

Ensure-A "@" $ServerIP
Ensure-A "www" $ServerIP
Ensure-A "ns1" $ServerIP
Ensure-A "ns2" $ServerIP

$nsRecords = Get-DnsServerResourceRecord -ZoneName $Domain -Name "@" -RRType NS -ErrorAction SilentlyContinue
foreach ($record in @($nsRecords)) {
    $name = $record.RecordData.NameServer
    if ($name) { $name = $name.TrimEnd('.') }
    if ($name -and $name -notin @($PrimaryNS, $SecondaryNS)) {
        try {
            Remove-DnsServerResourceRecord -ZoneName $Domain -InputObject $record -Force -ErrorAction Stop
            Log "Removed stale NS $name"
        }
        catch {
            Log "WARN: could not remove stale NS $name : $($_.Exception.Message)"
        }
    }
}

foreach ($ns in @($PrimaryNS, $SecondaryNS)) {
    $exists = $nsRecords | Where-Object { $_.RecordData.NameServer -eq "$ns." -or $_.RecordData.NameServer -eq $ns }
    if (-not $exists) {
        Add-DnsServerResourceRecord -ZoneName $Domain -Name "@" -NS -NameServer $ns -ErrorAction Stop
        Log "NS @ -> $ns"
    }
    else {
        Log "NS @ -> $ns already exists."
    }
}

try {
    # Set-DnsServerPrimaryZone has no -PrimaryServer parameter on Windows Server;
    # update the SOA record with dnscmd (supported data format).
    $soa = Get-DnsServerResourceRecord -ZoneName $Domain -Name "@" -RRType SOA -ErrorAction Stop
    $serial = [int]$soa.RecordData.SerialNumber + 1
    & dnscmd.exe 127.0.0.1 /recordadd $Domain "@" SOA "$PrimaryNS." "hostmaster.$Domain." $serial 3600 600 86400 300 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "dnscmd SOA update failed ($LASTEXITCODE)." }
    Log "SOA updated (primary=$PrimaryNS, serial=$serial)."
}
catch {
    Log "WARN: could not update SOA: $($_.Exception.Message)"
}

foreach ($protocol in @("UDP", "TCP")) {
    $ruleName = "iFarm DNS $protocol 53"
    if (-not (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue)) {
        New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol $protocol -LocalPort 53 -Action Allow | Out-Null
        Log "Firewall rule added: $ruleName"
    }
}

Start-Sleep -Seconds 2
try {
    $a = Resolve-DnsName -Name $Domain -Server 127.0.0.1 -Type A -ErrorAction Stop
    Log ("Resolve OK: " + (($a | Where-Object { $_.IPAddress } | ForEach-Object { $_.IPAddress }) -join ", "))
}
catch {
    Log "WARN: local resolve failed: $($_.Exception.Message)"
}

Log "DNS setup complete. NS: $PrimaryNS, $SecondaryNS (glue IP $ServerIP)"

if (-not $KeepTask) {
    try {
        Unregister-ScheduledTask -TaskName "iFarm-DNS-Setup" -Confirm:$false -ErrorAction SilentlyContinue
        Log "Startup task iFarm-DNS-Setup removed."
    }
    catch { }
}
