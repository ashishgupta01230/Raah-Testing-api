using Binsera.Core.Routes.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class RouteLegDayConfiguration : IEntityTypeConfiguration<RouteLegDay>
    {
        public void Configure(EntityTypeBuilder<RouteLegDay> builder)
        {
            builder.ToTable("raah_RouteLegDay");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.DayOfWeek).HasConversion<byte>().IsRequired();

            builder.HasIndex(x => new { x.RouteLegId, x.DayOfWeek }).IsUnique();

            builder.HasOne<RouteLeg>()
                .WithMany()
                .HasForeignKey(x => x.RouteLegId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
