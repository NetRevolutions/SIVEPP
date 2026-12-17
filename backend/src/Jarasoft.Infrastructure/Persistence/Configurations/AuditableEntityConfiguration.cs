using Jarasoft.Domain.Common;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Jarasoft.Infrastructure.Persistence.Configurations;

internal static class AuditableEntityConfiguration
{
    public const int AuditUserMaxLength = 256;

    public static void ConfigureAudit<T>(this EntityTypeBuilder<T> builder) where T : AuditableEntity
    {
        builder.Property(e => e.CreatedBy).HasMaxLength(AuditUserMaxLength).IsRequired();
        builder.Property(e => e.UpdatedBy).HasMaxLength(AuditUserMaxLength);
    }
}
