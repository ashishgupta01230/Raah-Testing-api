using Binsera.Core.Matching.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class MatchingRunConfiguration : IEntityTypeConfiguration<MatchingRun>
    {
        public void Configure(EntityTypeBuilder<MatchingRun> builder)
        {
            builder.ToTable("raah_MatchingRun");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Trigger).HasConversion<byte>().IsRequired();
            builder.Property(x => x.Status).HasConversion<byte>().IsRequired();
            builder.Property(x => x.ErrorSummary).HasMaxLength(2000);

            builder.HasIndex(x => new { x.Status, x.StartedAt });
        }
    }
}
