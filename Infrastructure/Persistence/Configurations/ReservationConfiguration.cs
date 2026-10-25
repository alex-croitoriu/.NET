using CampusMarket.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Infrastructure.Persistence.Configurations;

public sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.ListingId);
        builder.Property(r => r.BuyerId);
        builder.Property(r => r.CreatedAt);
        builder.Property(r => r.ExpiresAt);

        builder.Property(r => r.Status)
            .HasConversion<string>();
    }
}
