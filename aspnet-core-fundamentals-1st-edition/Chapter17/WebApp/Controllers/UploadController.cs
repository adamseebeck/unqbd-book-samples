using Microsoft.AspNetCore.Mvc;
using System.Buffers;

namespace WebApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UploadController : ControllerBase
{
    private readonly ILogger<UploadController> _logger;

    public UploadController(ILogger<UploadController> logger)
    {
        _logger = logger;
    }

    [HttpPost("stream")]
    public async Task<IActionResult> UploadStream()
    {
        var buffer = ArrayPool<byte>.Shared.Rent(8192);
        try
        {
            int bytesRead;
            long totalBytes = 0;
            while ((bytesRead = await Request.Body.ReadAsync(buffer)) > 0)
            {
                totalBytes += bytesRead;
                // Process buffer[0..bytesRead]
            }
            return Ok(new { bytesProcessed = totalBytes });
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }
}
