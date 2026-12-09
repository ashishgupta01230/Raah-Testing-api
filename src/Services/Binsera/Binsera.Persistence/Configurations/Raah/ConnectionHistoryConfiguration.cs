using Binsera.Core.Connections.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class ConnectionHistoryConfiguration : IEntityTypeConfiguration<ConnectionHistory>
    {
        public void Configure(EntityTypeBuilder<ConnectionHistory> builder)
        {
            builder.ToTable("raah_ConnectionHistory");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.EventType).HasConversion<byte>().IsRequired();
            builder.Property(x => x.ActorType).HasConversion<byte>().IsRequired();
            builder.Property(x => x.Detail).HasMaxLength(500);
            builder.Property(x => x.OccurredOnUtc).IsRequired();

            builder.HasIndex(x => new { x.ConnectionId, x.OccurredOnUtc });

            builder.HasOne<Connection>()
                .WithMany()
                .HasForeignKey(x => x.ConnectionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
