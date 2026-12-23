using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Configuration;
using WarehouseApi.Contracts.Responses.V1;
using WarehouseApi.Contracts.Responses.V2;
using WarehouseApi.Services;

namespace WarehouseApi.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
[ApiVersion(ApiVersionConstants.V1, Deprecated = true)]
[ApiVersion(ApiVersionConstants.V2)]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet("{orderId}")]
    [MapToApiVersion(ApiVersionConstants.V1)]
    [ProducesResponseType(typeof(OrderResponseV1), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderResponseV1>> GetV1(Guid orderId)
    {
        var order = await _orderService.GetByIdAsync(orderId);
        if (order is null) return NotFound();

        return Ok(new OrderResponseV1(
            order.OrderId,
            order.CustomerReference,
            order.Status,
            order.CreatedDate
        ));
    }

    [HttpGet("{orderId}")]
    [MapToApiVersion(ApiVersionConstants.V2)]
    [ProducesResponseType(typeof(OrderResponseV2), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderResponseV2>> GetV2(Guid orderId)
    {
        var order = await _orderService.GetByIdAsync(orderId);
        if (order is null) return NotFound();

        return Ok(new OrderResponseV2(
            order.OrderId,
            order.CustomerReference,
            order.Status,
            order.CreatedDate,
            order.FulfillmentWarehouseCode,
            order.TotalValue
        ));
    }
}
