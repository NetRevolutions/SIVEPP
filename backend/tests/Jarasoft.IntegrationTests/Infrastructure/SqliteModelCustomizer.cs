using Jarasoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Jarasoft.IntegrationTests.Infrastructure;

/// <summary>
/// SQLite no genera rowversion como SQL Server. Solo en pruebas se asigna un valor por defecto
/// para la columna, sin tocar el modelo de producción.
/// </summary>
internal sealed class SqliteModelCustomizer(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        modelBuilder.Entity<Product>().Property(p => p.RowVersion).HasDefaultValueSql("randomblob(8)");
    }
}
