
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalSystem.Data.Configurations;

public sealed class ContactMessageConfiguration
    : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> entity)
    {
        entity.ToTable("contact_messages");

        entity.HasKey(m => m.MessageId);

        entity.Property(m => m.MessageId)
            .HasColumnName("message_id")
            .ValueGeneratedOnAdd();

        entity.Property(m => m.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(m => m.Email)
            .HasColumnName("email")
            .HasMaxLength(150)
            .IsRequired();

        entity.Property(m => m.Subject)
            .HasColumnName("subject")
            .HasMaxLength(200)
            .IsRequired();

        entity.Property(m => m.Message)
            .HasColumnName("message")
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(m => m.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        entity.Property(m => m.IsRead)
            .HasColumnName("is_read")
            .HasDefaultValue(false)
            .IsRequired();
    }
}