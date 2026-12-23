using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/orders")]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
public class OrdersController : ControllerBase
{
    [HttpGet]
    [MapToApiVersion("1.0")]
    public ActionResult<IEnumerable<OrderV1>> GetOrdersV1()
    {
        // v1 implementation
        return new[] { new OrderV1(1) };
    }

    [HttpGet]
    [MapToApiVersion("2.0")]
    public ActionResult<IEnumerable<OrderV2>> GetOrdersV2([FromQuery] bool includeDetails)
    {
        // v2 implementation with enhanced data
        return new[] { new OrderV2(1, includeDetails ? "Shipped" : null) };
    }
}

public record OrderV1(int Id);
public record OrderV2(int Id, string? Status);
