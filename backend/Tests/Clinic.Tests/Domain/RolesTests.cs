using Clinic.Core.Common.Constants;
using Clinic.Core.Common.Security;

namespace Clinic.Tests.Domain;

/// <summary>بستهٔ نقش↔مجوز کلینیکی (در برابر تغییر ناخواستهٔ دسترسی‌ها).</summary>
public class RolesTests
{
    [Theory]
    [InlineData("admin")]
    [InlineData("manager")]
    [InlineData("doctor")]
    [InlineData("nurse")]
    [InlineData("receptionist")]
    public void ClinicalRoles_HaveCareReadWrite(string role)
    {
        var permissions = RolePermissions.ForRole(role);
        Assert.Contains(PermissionKeys.CareRead, permissions);
        Assert.Contains(PermissionKeys.CareWrite, permissions);
    }

    [Theory]
    [InlineData("cashier")]
    [InlineData("accountant")]
    public void FinanceRoles_ReadPatientsButCannotWriteClinical(string role)
    {
        var permissions = RolePermissions.ForRole(role);
        Assert.Contains(PermissionKeys.CareRead, permissions);
        Assert.DoesNotContain(PermissionKeys.CareWrite, permissions);
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("manager")]
    [InlineData("receptionist")]
    [InlineData("cashier")]
    [InlineData("accountant")]
    public void ReportsVisibleToManagementAndFinance(string role) =>
        Assert.Contains(PermissionKeys.ReportsRead, RolePermissions.ForRole(role));

    [Theory]
    [InlineData("doctor")]
    [InlineData("nurse")]
    [InlineData("user")]
    public void ReportsHiddenFromClinicalAndPatient(string role) =>
        Assert.DoesNotContain(PermissionKeys.ReportsRead, RolePermissions.ForRole(role));

    [Theory]
    [InlineData("admin")]
    [InlineData("manager")]
    [InlineData("nurse")]
    public void InventoryWriteForWarehousingRoles(string role) =>
        Assert.Contains(PermissionKeys.InventoryWrite, RolePermissions.ForRole(role));

    [Theory]
    [InlineData("doctor")]
    [InlineData("cashier")]
    [InlineData("accountant")]
    [InlineData("user")]
    public void InventoryWriteDeniedOthers(string role) =>
        Assert.DoesNotContain(PermissionKeys.InventoryWrite, RolePermissions.ForRole(role));

    [Theory]
    [InlineData("admin")]
    [InlineData("manager")]
    public void OnlyManagersManageSpecialtyCatalog(string role) =>
        Assert.Contains(PermissionKeys.SpecialtiesManage, RolePermissions.ForRole(role));

    [Theory]
    [InlineData("receptionist")]
    [InlineData("cashier")]
    public void PiiVisibleToReceptionAndCashier(string role) =>
        Assert.Contains(PermissionKeys.CarePii, RolePermissions.ForRole(role));

    [Theory]
    [InlineData("doctor")]
    [InlineData("nurse")]
    [InlineData("accountant")]
    public void PiiHiddenFromClinicalAndAccountant(string role) =>
        Assert.DoesNotContain(PermissionKeys.CarePii, RolePermissions.ForRole(role));

    [Fact]
    public void Admin_HasEveryKey()
    {
        var permissions = RolePermissions.ForRole("admin");
        foreach (var key in PermissionKeys.All)
            Assert.Contains(key, permissions);
    }

    [Fact]
    public void Patient_HasOnlyUpload()
    {
        var permissions = RolePermissions.ForRole("user");
        Assert.Contains(PermissionKeys.FilesUpload, permissions);
        Assert.DoesNotContain(PermissionKeys.CareWrite, permissions);
        Assert.DoesNotContain(PermissionKeys.BillingWrite, permissions);
    }

    [Fact]
    public void OnlyPatientIsSelfSelectable()
    {
        Assert.True(Roles.IsSelfSelectable("user"));
        Assert.False(Roles.IsSelfSelectable("doctor"));
        Assert.False(Roles.IsSelfSelectable("admin"));
    }

    [Fact]
    public void AllClinicRolesAreValid()
    {
        foreach (var role in new[] { "admin", "manager", "doctor", "nurse", "receptionist", "cashier", "accountant", "user" })
            Assert.True(Roles.IsValid(role), $"نقش {role} باید معتبر باشد.");
    }
}
