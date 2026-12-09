using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Members.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class LeadConfiguration : IEntityTypeConfiguration<Lead>
    {
        public void Configure(EntityTypeBuilder<Lead> builder)
        {
            builder.ToTable("raah_Lead");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.LeadNumber).HasMaxLength(16).IsRequired();
            builder.Property(x => x.ForStartCity).HasMaxLength(120);
            builder.Property(x => x.ForEndCity).HasMaxLength(120);
            builder.Property(x => x.MatchedStartCity).HasMaxLength(120);
            builder.Property(x => x.MatchedEndCity).HasMaxLength(120);
            builder.Property(x => x.Status).HasConversion<byte>().IsRequired();
            builder.Property(x => x.InputsHash).HasMaxLength(64);
            builder.Property(x => x.ConfigFingerprint).HasMaxLength(64);
            builder.Property(x => x.AvgTimeGapMinutes).HasPrecision(6, 2);

            builder.HasIndex(x => x.LeadNumber).IsUnique();
            builder.HasIndex(x => new { x.MatchGroupId, x.ForMemberId }).IsUnique();
            builder.HasIndex(x => new { x.ForMemberId, x.MatchedMemberId }).IsUnique();
            builder.HasIndex(x => new
            {
                x.ForMemberId,
                x.Status,
                x.LegsMatched,
                x.FullRouteLegs,
                x.TotalSharedPoints,
                x.AvgTimeGapMinutes,
                x.CommonDaysTotal,
                x.CreatedDate
            });
            builder.HasIndex(x => x.MatchedMemberId);
            builder.HasIndex(x => x.ForRouteId);
            builder.HasIndex(x => x.MatchedRouteId);

            builder.HasOne<Member>()
                .WithMany()
                .HasForeignKey(x => x.ForMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Member>()
                .WithMany()
                .HasForeignKey(x => x.MatchedMemberId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
