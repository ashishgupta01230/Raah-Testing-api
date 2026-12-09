using Binsera.Core.Members.Domain;
using Binsera.Core.Members.Domain.Raah;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Binsera.Persistence.Configurations.Raah
{
    public class MemberEmailChangeConfiguration : IEntityTypeConfiguration<MemberEmailChange>
    {
        public void Configure(EntityTypeBuilder<MemberEmailChange> builder)
        {
            builder.ToTable("raah_MemberEmailChange");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.NewEmail).HasMaxLength(256).IsRequired();
            builder.Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
            builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            builder.Property(x => x.Status).HasConversion<byte>().IsRequired();

            builder.HasIndex(x => new { x.MemberId, x.Status });
            builder.HasIndex(x => x.NormalizedEmail);
            builder.HasIndex(x => x.TokenHash).IsUnique();

            builder.HasOne<Member>()
                .WithMany()
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
