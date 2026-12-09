using Binsera.Core.Members.Domain;
using Binsera.Core.Members.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class MemberProfileConfiguration : IEntityTypeConfiguration<MemberProfile>
    {
        public void Configure(EntityTypeBuilder<MemberProfile> builder)
        {
            builder.ToTable("raah_MemberProfile");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.JourneyRole).HasConversion<byte>().IsRequired();
            builder.Property(x => x.VehicleType).HasConversion<byte>();
            builder.Property(x => x.RatingAverage).HasPrecision(2, 1);
            builder.Property(x => x.RowVersion).IsRowVersion();

            builder.HasIndex(x => x.MemberId).IsUnique();
            builder.HasIndex(x => x.JourneyRole);

            builder.HasOne<Member>()
                .WithOne()
                .HasForeignKey<MemberProfile>(x => x.MemberId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
