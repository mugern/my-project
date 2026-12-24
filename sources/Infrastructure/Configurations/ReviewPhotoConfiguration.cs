using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>Конфигурация хранения сущности ReviewPhoto.</summary>
internal sealed class ReviewPhotoConfiguration : IEntityTypeConfiguration<ReviewPhoto>
{
    public void Configure(EntityTypeBuilder<ReviewPhoto> entity)
    {
        entity.ToTable("ReviewPhotos");
        entity.HasKey(photo => photo.Id);
        entity.Property(photo => photo.ContentType).HasMaxLength(20).IsRequired();
        entity.Property(photo => photo.Content).IsRequired();
    }
}
