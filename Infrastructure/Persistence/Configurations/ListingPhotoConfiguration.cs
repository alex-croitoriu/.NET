using CampusMarket.Domain.Listings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Infrastructure.Persistence.Configurations;

public sealed class ListingPhotoConfiguration : IEntityTypeConfiguration<ListingPhoto>
{
    public void Configure(EntityTypeBuilder<ListingPhoto> builder)
    {
        builder.ToTable("ListingPhotos");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.ListingId).IsRequired();
        builder.Property(p => p.ContentType).IsRequired().HasMaxLength(50);
        builder.Property(p => p.SizeBytes).IsRequired();
        builder.Property(p => p.Position).IsRequired();
        builder.Property(p => p.UploadedAt).IsRequired();
    }
}
