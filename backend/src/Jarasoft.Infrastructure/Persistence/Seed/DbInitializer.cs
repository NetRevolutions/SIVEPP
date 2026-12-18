using Jarasoft.Application.Common.Security;
using Jarasoft.Domain.Entities;
using Jarasoft.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Jarasoft.Infrastructure.Persistence.Seed;

/// <summary>
/// Inicialización reproducible de la base de datos: aplica migraciones y carga datos semilla.
/// Es idempotente: se puede ejecutar en cada arranque sin duplicar datos.
/// </summary>
public sealed class DbInitializer(
    AppDbContext context,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<SeedOptions> seedOptions,
    ILogger<DbInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        // SQL Server (local/Docker) usa migraciones; otros proveedores (SQLite en pruebas) crean el esquema desde el modelo.
        if (context.Database.IsSqlServer())
        {
            await context.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await context.Database.EnsureCreatedAsync(cancellationToken);
        }

        await SeedRolesAsync();
        await SeedUserAsync(seedOptions.Value.Admin, AppRoles.Admin);
        await SeedUserAsync(seedOptions.Value.Operator, AppRoles.Operator);
        await SeedCatalogAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Rol {Role} creado", role);
            }
        }
    }

    private async Task SeedUserAsync(SeedUser seedUser, string role)
    {
        if (string.IsNullOrWhiteSpace(seedUser.Email) || string.IsNullOrWhiteSpace(seedUser.Password))
        {
            logger.LogWarning("Usuario semilla para el rol {Role} no configurado; se omite", role);
            return;
        }

        if (await userManager.FindByEmailAsync(seedUser.Email) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = seedUser.Email,
            Email = seedUser.Email,
            EmailConfirmed = true,
            FullName = seedUser.FullName
        };

        var result = await userManager.CreateAsync(user, seedUser.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"No se pudo crear el usuario semilla {seedUser.Email}: {errors}");
        }

        await userManager.AddToRoleAsync(user, role);
        logger.LogInformation("Usuario semilla {Email} creado con rol {Role}", seedUser.Email, role);
    }

    private async Task SeedCatalogAsync(CancellationToken cancellationToken)
    {
        if (await context.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var cafeCacao = new Category("Café y Cacao");
        var granos = new Category("Granos Andinos");
        var bebidas = new Category("Bebidas");
        var textiles = new Category("Textiles de Alpaca");
        var artesania = new Category("Artesanía");
        var temporada = new Category("Temporada Navideña");
        temporada.Deactivate(hasActiveProducts: false);

        context.Categories.AddRange(cafeCacao, granos, bebidas, textiles, artesania, temporada);
        await context.SaveChangesAsync(cancellationToken);

        var mateBurilado = new Product("Mate burilado de Huancayo", "Calabaza tallada a mano con escenas costumbristas.", 55.00m, 12, artesania.Id);
        mateBurilado.Deactivate();

        context.Products.AddRange(
            new Product("Café orgánico de Chanchamayo 500 g", "Café de altura, tostado medio, grano entero.", 38.90m, 120, cafeCacao.Id),
            new Product("Cacao en polvo de Cusco 250 g", "Cacao 100% natural sin azúcar.", 24.50m, 80, cafeCacao.Id),
            new Product("Chocolate 70% cacao de Piura 100 g", "Tableta elaborada con cacao blanco de Piura.", 12.90m, 150, cafeCacao.Id),
            new Product("Quinua blanca de Puno 1 kg", "Quinua perlada lista para cocinar.", 18.50m, 200, granos.Id),
            new Product("Kiwicha pop 500 g", "Kiwicha reventada, ideal para desayunos.", 9.90m, 90, granos.Id),
            new Product("Maíz morado 1 kg", "Maíz morado seleccionado para chicha y mazamorra.", 7.50m, 60, granos.Id),
            new Product("Pisco Quebranta 700 ml", "Pisco puro de uva quebranta, valle de Ica.", 65.00m, 40, bebidas.Id),
            new Product("Chicha morada concentrada 1 L", "Concentrado natural para preparar 5 litros.", 14.90m, 75, bebidas.Id),
            new Product("Chompa de alpaca bebé", "Tejida a mano en fibra de baby alpaca.", 189.00m, 15, textiles.Id),
            new Product("Chalina de alpaca", "Chalina tejida en telar, colores naturales.", 79.90m, 25, textiles.Id),
            new Product("Retablo ayacuchano pequeño", "Retablo artesanal de Ayacucho, 20 cm.", 120.00m, 10, artesania.Id),
            new Product("Toritos de Pucará (par)", "Cerámica tradicional de Puno.", 45.00m, 0, artesania.Id),
            mateBurilado);

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Catálogo semilla cargado");
    }
}
