using Binsera.Core.Matching.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class LeadCommonDayConfiguration : IEntityTypeConfiguration<LeadCommonDay>
    {
        public void Configure(EntityTypeBuilder<LeadCommonDay> builder)
        {
            builder.ToTable("raah_LeadCommonDay");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.DayOfWeek).HasConversion<byte>().IsRequired();

            builder.HasIndex(x => new { x.LeadLegResultId, x.DayOfWeek }).IsUnique();

            builder.HasOne<LeadLegResult>()
                .WithMany()
                .HasForeignKey(x => x.LeadLegResultId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
