using Binsera.Core.Routes.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class RoutePointConfiguration : IEntityTypeConfiguration<RoutePoint>
    {
        public void Configure(EntityTypeBuilder<RoutePoint> builder)
        {
            builder.ToTable("raah_RoutePoint");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
            builder.Property(x => x.NormalizedName).HasMaxLength(100).IsRequired();

            builder.HasIndex(x => new { x.RouteLegId, x.Order }).IsUnique();

            builder.HasOne<RouteLeg>()
                .WithMany()
                .HasForeignKey(x => x.RouteLegId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
