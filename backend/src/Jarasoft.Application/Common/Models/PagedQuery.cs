namespace Jarasoft.Application.Common.Models;

/// <summary>Parámetros base de paginación.</summary>
public abstract record PagedQuery
{
    public const int MaxPageSize = 100;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
