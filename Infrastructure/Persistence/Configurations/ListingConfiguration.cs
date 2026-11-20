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

        builder.Property(l => l.SellerId).IsRequired();

        builder.Property(l => l.Title)
            .IsRequired()
            .HasMaxLength(Listing.MaxTitleLength);

        builder.Property(l => l.Description)
            .IsRequired()
            .HasMaxLength(Listing.MaxDescriptionLength);

        builder.Property(l => l.Category).HasConversion<string>();
        builder.Property(l => l.Condition).HasConversion<string>();
        builder.Property(l => l.Status).HasConversion<string>();

        // Stored as a single "amount|currency" text column.
        builder.Property(l => l.AskingPrice)
            .IsRequired()
            .HasConversion(
                m => m.Amount.ToString(CultureInfo.InvariantCulture) + "|" + m.Currency,
                v => ParseMoney(v));

        builder.Property(l => l.Version).IsConcurrencyToken();

        builder.Property(l => l.CreatedAt).IsRequired();

        builder.HasMany(l => l.Reservations)
            .WithOne()
            .HasForeignKey(r => r.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(l => l.Reservations)
            .HasField("_reservations")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }

    // A separate method because spans (AsSpan) are not allowed inside the converter's expression tree.
    // A stored value that is not a valid Money is a technical failure, so .Value throwing is intended.
    private static Money ParseMoney(string value)
    {
        var separator = value.IndexOf('|');
        var amount = decimal.Parse(value.AsSpan(0, separator), CultureInfo.InvariantCulture);
        return Money.Create(amount, value[(separator + 1)..]).Value;
    }
}
