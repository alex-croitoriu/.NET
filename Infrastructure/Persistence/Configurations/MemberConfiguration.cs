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

        builder.Property(m => m.PasswordHash)
            .IsRequired()
            .HasMaxLength(Member.MaxPasswordHashLength);

        builder.Property(m => m.CreatedAt).IsRequired();
    }
}
