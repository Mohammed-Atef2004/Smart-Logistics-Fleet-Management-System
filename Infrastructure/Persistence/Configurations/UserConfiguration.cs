using Domain.Users;
using Domain.Users.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("DomainUsers"); 

        builder.HasKey(u => u.Id);

        // ========================
        // Email (Value Converter)
        // ========================
        builder.Property(u => u.Email)
            .HasConversion(
                email => email.Value,
                value => Email.FromDatabase(value)
            )
            .HasColumnName("Email")
            .IsRequired();

        // ========================
        // Username (Value Converter)
        // ========================
        builder.Property(u => u.Username)
            .HasConversion(
                username => username.Value,
                value => Username.FromDatabase(value)
            )
            .HasColumnName("Username")
            .IsRequired();

        builder.HasIndex(u => u.Username).IsUnique();

        // ========================
        // PhoneNumber (Value Converter)
        // ========================
        builder.Property(u => u.PhoneNumber)
            .HasConversion(
                phone => phone == null ? null : phone.Value,
                value => string.IsNullOrWhiteSpace(value) ? null : PhoneNumber.FromDatabase(value!))
            .HasColumnName("PhoneNumber");

        // ========================
        // FullName (Owned Type)
        // ========================
        builder.OwnsOne(u => u.FullName, name =>
        {
            name.Property(n => n.FirstName)
                .HasColumnName("FirstName")
                .IsRequired()
                .HasMaxLength(100);

            name.Property(n => n.LastName)
                .HasColumnName("LastName")
                .IsRequired()
                .HasMaxLength(100);
        });

        builder.Navigation(u => u.FullName).IsRequired();
        builder.Property(u => u.IdentityId)
                .HasColumnName("IdentityId")
                .IsRequired();

        builder.HasIndex(u => u.IdentityId)
            .IsUnique();

        // Soft-delete timestamp lives on Entity<TId>. It is mapped to the
        // historical "DeletedAt" column so existing rows keep their value;
        // the duplicate "DeletedAtUtc" column is no longer used.
        builder.Property(u => u.DeletedAtUtc)
            .HasColumnName("DeletedAt");

        // ========================
        // Password History (field-only property)
        // ========================
        // _passwordHashes holds the last N BCrypt hashes used by
        // PasswordMustNotBeReusedRule. Stored as a JSON string.
        builder.Property<List<string>>("_passwordHashes")
            .HasConversion(
                hashes => JsonSerializer.Serialize(hashes, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>())
            .HasColumnName("PasswordHashes");
    }
}
