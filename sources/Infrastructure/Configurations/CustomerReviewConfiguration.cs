using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>Конфигурация хранения сущности CustomerReview.</summary>
internal sealed class CustomerReviewConfiguration : IEntityTypeConfiguration<CustomerReview>
{
    public void Configure(EntityTypeBuilder<CustomerReview> entity)
    {
        entity.ToTable("Reviews", table =>
        {
            table.HasCheckConstraint("CK_Reviews_Rating", "\"Rating\" IS NULL OR \"Rating\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("CK_Reviews_Text", "\"Text\" IS NULL OR length(\"Text\") BETWEEN 1 AND 1000");
        });
        entity.HasKey(review => review.Id);
        entity.Property(review => review.DeviceHash).HasMaxLength(64).IsRequired();
        entity.HasIndex(review => review.DeviceHash).IsUnique().HasDatabaseName("IX_Reviews_ActiveDevice").HasFilter("\"DeletedAt\" IS NULL");
        entity.Property(review => review.RecoveryHash).HasMaxLength(64);
        entity.HasIndex(review => review.RecoveryHash).IsUnique();
        entity.HasIndex(review => review.CreatedAt);
        entity.Property(review => review.Name).HasMaxLength(60);
        entity.Property(review => review.Text).HasMaxLength(CustomerReview.MaximumTextLength);
        entity.Property(review => review.Version).IsConcurrencyToken();
        entity.HasMany(review => review.Photos).WithOne().HasForeignKey(photo => photo.ReviewId).OnDelete(DeleteBehavior.Cascade);
        entity.Navigation(review => review.Photos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
