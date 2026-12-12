using CampusMarket.Domain.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Infrastructure.Persistence.Configurations;

public sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.DisplayName)
            .IsRequired()
            .HasMaxLength(Member.MaxDisplayNameLength);

        builder.Property(m => m.Email)
            .IsRequired()
            .HasMaxLength(Email.MaxLength)
            .HasConversion(e => e.Value, v => Email.Create(v).Value);

        builder.HasIndex(m => m.Email).IsUnique();

        // Null for members who only sign in with Google.
        builder.Property(m => m.PasswordHash)
            .HasMaxLength(Member.MaxPasswordHashLength);

        builder.Property(m => m.GoogleSubject)
            .HasMaxLength(Member.MaxGoogleSubjectLength);

        // One member per Google account. SQLite allows any number of NULLs in a UNIQUE index, so password-only members don't clash.
        builder.HasIndex(m => m.GoogleSubject).IsUnique();

        builder.Property(m => m.CreatedAt).IsRequired();
    }
}
