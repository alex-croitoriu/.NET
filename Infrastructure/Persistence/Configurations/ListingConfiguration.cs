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

        builder.Property(l => l.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Condition).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);

        builder.ComplexProperty(l => l.AskingPrice, price =>
        {
            price.Property(m => m.Amount).HasConversion<double>();
            price.Property(m => m.Currency).IsRequired().HasMaxLength(3);
        });

        // Optional complex properties: null in the domain means NULL columns in the table.
        builder.ComplexProperty(l => l.OriginalPrice, price =>
        {
            price.Property(m => m.Amount).HasConversion<double>();
            price.Property(m => m.Currency).IsRequired().HasMaxLength(3);
        });

        builder.ComplexProperty(l => l.SoldPrice, price =>
        {
            price.Property(m => m.Amount).HasConversion<double>();
            price.Property(m => m.Currency).IsRequired().HasMaxLength(3);
        });

        builder.Property(l => l.PurchasedOn);
        builder.Property(l => l.SoldAt);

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

        builder.HasMany(l => l.Photos)
            .WithOne()
            .HasForeignKey(p => p.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(l => l.Photos)
            .HasField("_photos")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
