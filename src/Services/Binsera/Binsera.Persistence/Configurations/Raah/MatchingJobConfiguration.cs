using Binsera.Core.Matching.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class MatchingJobConfiguration : IEntityTypeConfiguration<MatchingJob>
    {
        public void Configure(EntityTypeBuilder<MatchingJob> builder)
        {
            builder.ToTable("raah_MatchingJob");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Trigger).HasConversion<byte>().IsRequired();
            builder.Property(x => x.Status).HasConversion<byte>().IsRequired();
            builder.Property(x => x.LastError).HasMaxLength(1000);
            builder.Property(x => x.DedupeKey).HasMaxLength(120);

            builder.HasIndex(x => new { x.Status, x.EnqueuedAt });
            builder.HasIndex(x => x.DedupeKey)
                .IsUnique()
                .HasFilter("[Status] = 1 AND [IsDeleted] = 0")
                .HasDatabaseName("UX_RaahMatchingJob_PendingDedupe");
        }
    }
}
