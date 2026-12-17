namespace Jarasoft.Domain.Common;

/// <summary>
/// Entidad base con identificador y datos de auditoría.
/// Los campos de auditoría los completa la capa de persistencia al guardar cambios,
/// mediante MarkCreated / MarkUpdated (ver AuditableEntityInterceptor en Infrastructure).
/// </summary>
public abstract class AuditableEntity
{
    public int Id { get; protected set; }

    public DateTime CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTime? UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    public void MarkCreated(DateTime utcNow, string user)
    {
        CreatedAt = utcNow;
        CreatedBy = user;
    }

    public void MarkUpdated(DateTime utcNow, string user)
    {
        UpdatedAt = utcNow;
        UpdatedBy = user;
    }
}
