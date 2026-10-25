using System.Globalization;
using CampusMarket.Domain.Listings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Infrastructure.Persistence.Configurations;

public sealed class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();

        builder.Property(l => l.SellerId);

        builder.Property(l => l.Title)
            .IsRequired()
            .HasMaxLength(Listing.MaxTitleLength);

        builder.Property(l => l.Description)
            .IsRequired()
            .HasMaxLength(Listing.MaxDescriptionLength);

        builder.Property(l => l.Category).HasConversion<string>();
        builder.Property(l => l.Condition).HasConversion<string>();
        builder.Property(l => l.Status).HasConversion<string>();

        builder.Property(l => l.Version).IsConcurrencyToken();

        builder.Property(l => l.CreatedAt);

        // ValueConverter ("amount|currency"), because EF cannot bind a ComplexProperty to the Listing constructor's askingPrice parameter.
        builder.Property(l => l.AskingPrice)
            .IsRequired()
            .HasConversion(
                m => m.Amount.ToString(CultureInfo.InvariantCulture) + "|" + m.Currency,
                v => Money.Create(
                    decimal.Parse(v.Substring(0, v.IndexOf('|')), CultureInfo.InvariantCulture),
                    v.Substring(v.IndexOf('|') + 1)));

        builder.HasMany(l => l.Reservations)
            .WithOne()
            .HasForeignKey(r => r.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(l => l.Reservations)
            .HasField("_reservations")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
