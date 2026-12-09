using Binsera.Core.Matching.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class LeadLegResultConfiguration : IEntityTypeConfiguration<LeadLegResult>
    {
        public void Configure(EntityTypeBuilder<LeadLegResult> builder)
        {
            builder.ToTable("raah_LeadLegResult");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.LegType).HasConversion<byte>().IsRequired();
            builder.Property(x => x.MatchType).HasConversion<byte>().IsRequired();

            builder.HasIndex(x => new { x.LeadId, x.LegType }).IsUnique();

            builder.HasOne<Lead>()
                .WithMany()
                .HasForeignKey(x => x.LeadId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
