using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Jarasoft.Infrastructure.Persistence;

/// <summary>
/// Todas las fechas se guardan en UTC. Al leerlas, SQL Server no conserva el "Kind", así que se marca
/// como UTC para que la API las serialice con sufijo "Z" y el frontend las convierta a la hora local.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
