using Jarasoft.Application.Common.Models;
using Jarasoft.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jarasoft.Api.Controllers;

/// <summary>Registro y consulta de órdenes (roles Admin y Operator).</summary>
[ApiController]
[Route("api/orders")]
[Authorize]
[Produces("application/json")]
public sealed class OrdersController(IOrderAppService orderService) : ControllerBase
{
    /// <summary>Historial de órdenes con filtros por rango de fechas (UTC) y estado, paginado.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> Search([FromQuery] OrderFilter filter, CancellationToken ct)
        => Ok(await orderService.SearchAsync(filter, ct));

    /// <summary>Detalle de una orden con sus ítems.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailDto>> Get(int id, CancellationToken ct)
        => Ok(await orderService.GetByIdAsync(id, ct));

    /// <summary>
    /// Registra una orden. El servicio interno valida ítems, cantidades y stock, y calcula los importes;
    /// el total nunca se recibe del cliente.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<OrderDetailDto>> Create(CreateOrderRequest request, CancellationToken ct)
    {
        var order = await orderService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }
}
