using Binsera.Core.Leads.Domain.Raah;
using Binsera.Core.Matching.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class LeadHistoryConfiguration : IEntityTypeConfiguration<LeadHistory>
    {
        public void Configure(EntityTypeBuilder<LeadHistory> builder)
        {
            builder.ToTable("raah_LeadHistory");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.EventType).HasConversion<byte>().IsRequired();
            builder.Property(x => x.ActorType).HasConversion<byte>().IsRequired();
            builder.Property(x => x.Detail).HasMaxLength(500);
            builder.Property(x => x.OccurredOnUtc).IsRequired();

            builder.HasIndex(x => new { x.LeadId, x.OccurredOnUtc });

            builder.HasOne<Lead>()
                .WithMany()
                .HasForeignKey(x => x.LeadId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
