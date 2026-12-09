using Binsera.Core.Matching.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class LeadPointPairConfiguration : IEntityTypeConfiguration<LeadPointPair>
    {
        public void Configure(EntityTypeBuilder<LeadPointPair> builder)
        {
            builder.ToTable("raah_LeadPointPair");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ForPointName).HasMaxLength(100);
            builder.Property(x => x.MatchedPointName).HasMaxLength(100);
            builder.Property(x => x.Similarity).HasPrecision(5, 2);

            builder.HasIndex(x => new { x.LeadLegResultId, x.Sequence }).IsUnique();

            builder.HasOne<LeadLegResult>()
                .WithMany()
                .HasForeignKey(x => x.LeadLegResultId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
