using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.ObjectPool;
using System.Buffers;
using System.Text;

namespace WebApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IngestionController : ControllerBase
{
    private readonly ObjectPool<StringBuilder> _stringBuilderPool;
    private readonly ILogger<IngestionController> _logger;

    public IngestionController(ObjectPool<StringBuilder> stringBuilderPool, ILogger<IngestionController> logger)
    {
        _stringBuilderPool = stringBuilderPool;
        _logger = logger;
    }

    [HttpPost("batch")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10 MB: the result stays in memory
    public async Task<IActionResult> ProcessBatch()
    {
        var byteBuffer = ArrayPool<byte>.Shared.Rent(16384);
        var charBuffer = ArrayPool<char>.Shared.Rent(Encoding.UTF8.GetMaxCharCount(byteBuffer.Length));
        var stringBuilder = _stringBuilderPool.Get();
        var decoder = Encoding.UTF8.GetDecoder();

        // State for partial lines spanning buffer boundaries
        var partialLineBuffer = ArrayPool<char>.Shared.Rent(16384);
        int partialLineLength = 0;

        try
        {
            int bytesRead;
            while ((bytesRead = await Request.Body.ReadAsync(byteBuffer)) > 0)
            {
                int charsConverted = decoder.GetChars(
                    byteBuffer, 0, bytesRead,
                    charBuffer, 0, flush: false);

                ProcessBuffer(
                    charBuffer.AsSpan(0, charsConverted),
                    partialLineBuffer,
                    ref partialLineLength,
                    stringBuilder);
            }

            // Flush a character cut off at the end of the stream
            int finalChars = decoder.GetChars(byteBuffer, 0, 0, charBuffer, 0, flush: true);
            ProcessBuffer(
                charBuffer.AsSpan(0, finalChars),
                partialLineBuffer,
                ref partialLineLength,
                stringBuilder);

            // Process any remaining partial line
            if (partialLineLength > 0)
            {
                ProcessLine(partialLineBuffer.AsSpan(0, partialLineLength), stringBuilder);
            }

            return Ok(new { charactersWritten = stringBuilder.Length });
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(byteBuffer, clearArray: true);
            ArrayPool<char>.Shared.Return(charBuffer, clearArray: true);
            ArrayPool<char>.Shared.Return(partialLineBuffer, clearArray: true);
            _stringBuilderPool.Return(stringBuilder);
        }
    }

    private void ProcessBuffer(
        ReadOnlySpan<char> data,
        char[] partialLineBuffer,
        ref int partialLineLength,
        StringBuilder accumulator)
    {
        int lineStart = 0;

        for (int i = 0; i < data.Length; i++)
        {
            if (data[i] == '\n')
            {
                var lineSegment = data.Slice(lineStart, i - lineStart).TrimEnd('\r');

                if (partialLineLength > 0)
                {
                    // Combine previous partial line with current segment
                    if (partialLineLength + lineSegment.Length > partialLineBuffer.Length)
                    {
                        throw new BadHttpRequestException(
                            "Line exceeds maximum length",
                            StatusCodes.Status413PayloadTooLarge);
                    }

                    lineSegment.CopyTo(partialLineBuffer.AsSpan(partialLineLength));
                    ProcessLine(
                        partialLineBuffer.AsSpan(0, partialLineLength + lineSegment.Length).TrimEnd('\r'),
                        accumulator);
                    partialLineLength = 0;
                }
                else
                {
                    ProcessLine(lineSegment, accumulator);
                }

                lineStart = i + 1;
            }
        }

        // Retain incomplete line for next buffer
        if (lineStart < data.Length)
        {
            var remaining = data.Slice(lineStart);
            if (partialLineLength + remaining.Length > partialLineBuffer.Length)
            {
                throw new BadHttpRequestException(
                    "Line exceeds maximum length",
                    StatusCodes.Status413PayloadTooLarge);
            }
            remaining.CopyTo(partialLineBuffer.AsSpan(partialLineLength));
            partialLineLength += remaining.Length;
        }
    }

    private void ProcessLine(ReadOnlySpan<char> line, StringBuilder accumulator)
    {
        int fieldStart = 0;
        for (int i = 0; i <= line.Length; i++)
        {
            if (i == line.Length || line[i] == ',')
            {
                var field = line.Slice(fieldStart, i - fieldStart);
                accumulator.Append(field);
                accumulator.Append('|');
                fieldStart = i + 1;
            }
        }
        accumulator.AppendLine();
    }
}
