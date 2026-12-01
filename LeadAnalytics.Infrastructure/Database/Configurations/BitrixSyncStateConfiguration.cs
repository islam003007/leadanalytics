using LeadAnalytics.Domain.Integrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadAnalytics.Infrastructure.Database.Configurations;

internal class BitrixSyncStateConfiguration : IEntityTypeConfiguration<BitrixSyncState>
{
    public void Configure(EntityTypeBuilder<BitrixSyncState> builder)
    {
        builder.ToTable("BitrixSyncStates");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.LastSuccessfulSyncAtUtc).HasColumnType("timestamp with time zone");
        builder.Property(x => x.LastFullSyncAtUtc).HasColumnType("timestamp with time zone");
        builder.Property(x => x.LastAttemptAtUtc).HasColumnType("timestamp with time zone");
        builder.Property(x => x.LastError).HasMaxLength(2000);
    }
}
