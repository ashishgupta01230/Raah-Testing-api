using Binsera.Core.Routes.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class RouteLegConfiguration : IEntityTypeConfiguration<RouteLeg>
    {
        public void Configure(EntityTypeBuilder<RouteLeg> builder)
        {
            builder.ToTable("raah_RouteLeg");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.LegType).HasConversion<byte>().IsRequired();

            builder.HasIndex(x => new { x.RouteVersionId, x.LegType }).IsUnique();

            builder.HasOne<RouteVersion>()
                .WithMany()
                .HasForeignKey(x => x.RouteVersionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
