using Binsera.Core.Connections.Domain.Raah;
using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Members.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class ConnectionConfiguration : IEntityTypeConfiguration<Connection>
    {
        public void Configure(EntityTypeBuilder<Connection> builder)
        {
            builder.ToTable("raah_Connection");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ConnectionNumber).HasMaxLength(20).IsRequired();
            builder.Property(x => x.RequestMessage).HasMaxLength(150).IsRequired();
            builder.Property(x => x.Status).HasConversion<byte>().IsRequired();
            builder.Property(x => x.EndReason).HasConversion<byte>();
            builder.Property(x => x.SenderRouteNumber).HasMaxLength(20);
            builder.Property(x => x.ReceiverRouteNumber).HasMaxLength(20);
            builder.Property(x => x.SenderRouteSnapshotJson);
            builder.Property(x => x.ReceiverRouteSnapshotJson);
            builder.Property(x => x.MatchSnapshotJson);

            builder.HasIndex(x => x.ConnectionNumber).IsUnique();
            builder.HasIndex(x => new { x.LowerMemberId, x.HigherMemberId, x.Status });
            builder.HasIndex(x => new { x.SenderMemberId, x.Status, x.SentOnUtc });
            builder.HasIndex(x => new { x.ReceiverMemberId, x.Status, x.SentOnUtc });
            builder.HasIndex(x => x.ExpiresOnUtc)
                .HasFilter("[Status] = 1");

            builder.HasOne<Member>()
                .WithMany()
                .HasForeignKey(x => x.SenderMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Member>()
                .WithMany()
                .HasForeignKey(x => x.ReceiverMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Lead>()
                .WithMany()
                .HasForeignKey(x => x.LeadId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
