using Clinic.Core.Common.Entities;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Files.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(user => user.Id);

        builder.Property(user => user.FullName).HasMaxLength(200).IsRequired();
        builder.Property(user => user.FirstName).HasMaxLength(100);
        builder.Property(user => user.LastName).HasMaxLength(100);

        builder.Property(user => user.Email).HasMaxLength(256).IsRequired();

        /* ⚠️ ایندکس یکتا روی ایمیل: تنها نگهبان واقعی یکتایی در برابر
           درخواست‌های هم‌زمان است. فیلتر WHERE Email <> '' چون کاربران
           OTP-محور ایمیل ندارند (ADR-015). */
        builder.HasIndex(user => user.Email)
            .IsUnique()
            .HasFilter("[Email] <> ''");

        builder.Property(user => user.PasswordHash).HasMaxLength(255).IsRequired();
        builder.Property(user => user.SecurityStamp).HasMaxLength(64).IsRequired();

        /* ایندکس یکتا روی موبایل با فیلتر NULL — حساب‌های بوت‌استرپ موبایل ندارند. */
        builder.HasIndex(user => user.Mobile)
            .IsUnique()
            .HasFilter("[Mobile] IS NOT NULL");

        builder.Property(user => user.Mobile).HasMaxLength(Core.Common.MobileNumbers.StorageLength);
        builder.Property(user => user.ProfileCompletedAt);

        builder.HasIndex(user => user.IsActive);

        builder.HasIndex(user => user.ProfileCompletedAt)
            .HasFilter("[ProfileCompletedAt] IS NULL");

        builder.HasMany(user => user.RoleAssignments)
            .WithOne(role => role.User)
            .HasForeignKey(role => role.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles");
        builder.HasKey(role => role.Id);

        builder.Property(role => role.Role).HasMaxLength(32).IsRequired();
        builder.Property(role => role.Status)
            .HasMaxLength(16)
            .IsRequired()
            .HasDefaultValue("active");
        builder.Property(role => role.ReviewNote).HasMaxLength(500);

        // یک کاربر نمی‌تواند یک نقش را دو بار داشته باشد.
        builder.HasIndex(role => new { role.UserId, role.Role }).IsUnique();
        builder.HasIndex(role => new { role.Status, role.RequestedAt });
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(token => token.Id);

        builder.Property(token => token.TokenHash).HasMaxLength(128).IsRequired();

        /* ⚠️ ایندکس یکتا روی هش: جست‌وجوی هر تمدید نشست از این مسیر می‌گذرد. */
        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.HasIndex(token => new { token.UserId, token.ExpiresAt });

        builder.Property(token => token.CreatedByIp).HasMaxLength(64);
        builder.Property(token => token.RevokedByIp).HasMaxLength(64);

        builder.HasOne(token => token.User)
            .WithMany()
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class OtpCodeConfiguration : IEntityTypeConfiguration<OtpCode>
{
    public void Configure(EntityTypeBuilder<OtpCode> builder)
    {
        builder.ToTable("OtpCodes");
        builder.HasKey(code => code.Id);

        builder.Property(code => code.Mobile).HasMaxLength(Core.Common.MobileNumbers.StorageLength).IsRequired();
        builder.Property(code => code.CodeHash).HasMaxLength(255).IsRequired();
        builder.Property(code => code.Purpose).HasMaxLength(32).IsRequired();
        builder.Property(code => code.RequestedIp).HasMaxLength(64);

        /* ⚠️ ایندکس ترکیبی: هر درخواست Verify دقیقاً «آخرین کد این موبایل با
           این هدف» را می‌خواهد. */
        builder.HasIndex(code => new { code.Mobile, code.Purpose, code.CreatedAt });
    }
}

public sealed class SensitiveChangeRequestConfiguration
    : IEntityTypeConfiguration<SensitiveChangeRequest>
{
    public void Configure(EntityTypeBuilder<SensitiveChangeRequest> builder)
    {
        builder.ToTable("SensitiveChangeRequests");
        builder.HasKey(request => request.Id);

        builder.Property(request => request.FieldKey).HasMaxLength(64).IsRequired();
        builder.Property(request => request.OldValue).HasMaxLength(500);
        builder.Property(request => request.NewValue).HasMaxLength(500).IsRequired();
        builder.Property(request => request.Status).HasMaxLength(32).IsRequired();
        builder.Property(request => request.Note).HasMaxLength(1000);

        builder.HasIndex(request => new { request.OwnerId, request.CreatedAt });
        builder.HasIndex(request => new { request.Status, request.CreatedAt });
    }
}

public sealed class MediaFileConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.ToTable("MediaFiles");
        builder.HasKey(file => file.Id);

        builder.Property(file => file.OriginalName)
            .HasMaxLength(MediaFile.OriginalNameMaxLength)
            .IsRequired();

        builder.Property(file => file.StorageKey).HasMaxLength(300).IsRequired();
        builder.Property(file => file.ContentType).HasMaxLength(150).IsRequired();

        /* ⚠️ ایندکس یکتا روی کلید ذخیره‌سازی. */
        builder.HasIndex(file => file.StorageKey).IsUnique();
        builder.HasIndex(file => new { file.OwnerId, file.CreatedAt });

        builder.HasQueryFilter(file => !file.IsDeleted);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(log => log.Id);

        builder.Property(log => log.Action).HasMaxLength(100).IsRequired();
        builder.Property(log => log.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(log => log.EntityId).HasMaxLength(100);
        builder.Property(log => log.Details).HasMaxLength(2000).IsRequired();
        builder.Property(log => log.IpAddress).HasMaxLength(64);
        builder.Property(log => log.UserAgent).HasMaxLength(512);

        builder.HasIndex(log => log.CreatedAt);
        builder.HasIndex(log => new { log.UserId, log.CreatedAt });
        builder.HasIndex(log => log.Action);
    }
}
