using Jarasoft.Application.Common.Exceptions;
using Jarasoft.Application.Common.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Jarasoft.Infrastructure.Persistence;

/// <summary>
/// Confirma los cambios y traduce errores de persistencia a excepciones de aplicación,
/// para que las capas superiores no dependan de EF Core ni de SQL Server.
/// </summary>
public sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    private const int SqlUniqueIndexViolation = 2601;
    private const int SqlUniqueConstraintViolation = 2627;

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "El registro fue modificado por otro usuario. Actualiza la información e inténtalo nuevamente.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlUniqueIndexViolation or SqlUniqueConstraintViolation })
        {
            throw new ConflictException("Ya existe un registro con los mismos datos únicos.");
        }
    }
}
