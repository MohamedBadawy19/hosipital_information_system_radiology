
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalSystem.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> entity)
    {
        entity.ToTable("users", table =>
        {
            table.HasCheckConstraint(
                "ck_users_role_id",
                "role_id IN (1, 2, 3, 4)");
        });

        entity.HasKey(user => user.UserId);

        entity.Property(user => user.UserId)
            .HasColumnName("user_id")
            .ValueGeneratedOnAdd();

        entity.Property(user => user.RoleId)
            .HasColumnName("role_id")
            .HasConversion<int>()
            .IsRequired();

        entity.Property(user => user.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(user => user.Email)
            .HasColumnName("email")
            .HasMaxLength(150)
            .IsRequired();

        entity.Property(user => user.PasswordHash)
            .HasColumnName("password_hash")
            .IsRequired();

        entity.Property(user => user.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        entity.Property(user => user.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        entity.HasIndex(user => user.Email)
            .IsUnique()
            .HasDatabaseName("ux_users_email");
    }
}