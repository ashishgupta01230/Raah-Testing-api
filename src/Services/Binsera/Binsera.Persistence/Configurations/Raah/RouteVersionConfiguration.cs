using Binsera.Core.Routes.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class RouteVersionConfiguration : IEntityTypeConfiguration<RouteVersion>
    {
        public void Configure(EntityTypeBuilder<RouteVersion> builder)
        {
            builder.ToTable("raah_RouteVersion");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.StartCityName).HasMaxLength(120);
            builder.Property(x => x.EndCityName).HasMaxLength(120);
            builder.Property(x => x.ChangeReason).HasConversion<byte>().IsRequired();

            builder.HasIndex(x => new { x.RouteId, x.VersionNo }).IsUnique();
            builder.HasIndex(x => x.RouteId)
                .IsUnique()
                .HasFilter("[IsCurrent] = 1 AND [IsDeleted] = 0")
                .HasDatabaseName("UX_RaahRouteVersion_Current");

            builder.HasOne<Route>()
                .WithMany()
                .HasForeignKey(x => x.RouteId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
