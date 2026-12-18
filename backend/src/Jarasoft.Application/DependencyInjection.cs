using FluentValidation;
using Jarasoft.Application.Categories;
using Jarasoft.Application.Orders;
using Jarasoft.Application.Products;
using Microsoft.Extensions.DependencyInjection;

namespace Jarasoft.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IOrderAppService, OrderAppService>();

        return services;
    }
}
