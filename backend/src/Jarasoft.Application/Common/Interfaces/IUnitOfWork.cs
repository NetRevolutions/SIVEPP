namespace Jarasoft.Application.Common.Interfaces;

/// <summary>Confirma en una sola transacción los cambios realizados por los repositorios.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
