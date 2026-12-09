using Binsera.Core.Members.Domain;
using Binsera.Core.Routes.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class RouteConfiguration : IEntityTypeConfiguration<Route>
    {
        public void Configure(EntityTypeBuilder<Route> builder)
        {
            builder.ToTable("raah_Route");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.RouteNumber).HasMaxLength(16).IsRequired();
            builder.Property(x => x.RouteType).HasConversion<byte>().IsRequired();
            builder.Property(x => x.Status).HasConversion<byte>().IsRequired();
            builder.Property(x => x.DeactivationReasonCode).HasConversion<byte>();
            builder.Property(x => x.RowVersion).IsRowVersion();

            builder.HasIndex(x => x.RouteNumber).IsUnique();
            builder.HasIndex(x => new { x.MemberId, x.Status });
            builder.HasIndex(x => x.MemberId, "UX_RaahRoute_Member_Active")
                .IsUnique()
                .HasFilter("[Status] = 2 AND [IsDeleted] = 0");
            builder.HasIndex(x => x.MemberId, "UX_RaahRoute_Member_Draft")
                .IsUnique()
                .HasFilter("[Status] = 1 AND [IsDeleted] = 0");

            builder.HasOne<Member>()
                .WithMany()
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
