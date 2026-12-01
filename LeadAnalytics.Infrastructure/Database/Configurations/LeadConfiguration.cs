using LeadAnalytics.Domain.Constants;
using LeadAnalytics.Domain.Leads;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadAnalytics.Infrastructure.Database.Configurations;

internal class LeadConfiguration : IEntityTypeConfiguration<Lead>
{
    public void Configure(EntityTypeBuilder<Lead> builder)
    {
        builder.ToTable("Leads");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.BitrixId)
            .IsRequired();

        builder.HasIndex(x => x.BitrixId)
            .IsUnique();

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(LeadConstants.TitleMaxLength);

        builder.Property(x => x.FirstName).HasMaxLength(LeadConstants.NameMaxLength);
        builder.Property(x => x.LastName).HasMaxLength(LeadConstants.NameMaxLength);
        builder.Property(x => x.Phone).HasMaxLength(LeadConstants.PhoneMaxLength);
        builder.Property(x => x.Email).HasMaxLength(LeadConstants.EmailMaxLength);
        builder.Property(x => x.SourceId).HasMaxLength(LeadConstants.SourceIdMaxLength);
        builder.Property(x => x.SourceName).HasMaxLength(LeadConstants.SourceNameMaxLength);
        builder.Property(x => x.StatusId).HasMaxLength(LeadConstants.StatusIdMaxLength);
        builder.Property(x => x.StatusName).HasMaxLength(LeadConstants.StatusNameMaxLength);
        builder.Property(x => x.AssignedToName).HasMaxLength(LeadConstants.AssignedToNameMaxLength);

        builder.Property(x => x.CreatedAtUtc).HasColumnType("timestamp with time zone");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("timestamp with time zone");
        builder.Property(x => x.SyncedAtUtc).HasColumnType("timestamp with time zone");
        builder.Property(x => x.DeletedAtUtc).HasColumnType("timestamp with time zone");

        builder.Property(x => x.IsDeleted).HasDefaultValue(false);

        builder.HasIndex(x => new { x.IsDeleted, x.CreatedAtUtc });
        builder.HasIndex(x => x.StatusId);
        builder.HasIndex(x => x.SourceId);
        builder.HasIndex(x => x.AssignedToId);
        builder.HasIndex(x => x.UpdatedAtUtc);
    }
}
