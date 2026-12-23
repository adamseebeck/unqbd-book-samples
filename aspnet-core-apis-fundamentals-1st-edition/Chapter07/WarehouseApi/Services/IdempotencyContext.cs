using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace WarehouseApi.Services;

public class IdempotencyContext
{
    private readonly ConcurrentDictionary<string, IdempotencyEntry> _entries = new();
    private readonly TimeSpan _expiration = TimeSpan.FromHours(24);

    public bool TryGetEntry(string key, out IdempotencyEntry? entry)
    {
        if (_entries.TryGetValue(key, out entry))
        {
            if (DateTime.UtcNow - entry.Timestamp > _expiration)
            {
                _entries.TryRemove(key, out _);
                entry = null;
                return false;
            }
            return true;
        }
        return false;
    }

    public void Store(string key, object response, int statusCode, string requestHash)
    {
        var entry = new IdempotencyEntry(response, statusCode, requestHash, DateTime.UtcNow);
        _entries.TryAdd(key, entry);
    }

    private string ComputeHash(string warehouseCode, string productSku, int quantityChange, string reasonCode)
    {
        var input = $"{warehouseCode}|{productSku}|{quantityChange}|{reasonCode}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToBase64String(bytes);
    }

    public string CreateRequestHash(string warehouseCode, string productSku, int quantityChange, string reasonCode)
    {
        return ComputeHash(warehouseCode, productSku, quantityChange, reasonCode);
    }

    public bool ValidateRequestHash(IdempotencyEntry entry, string warehouseCode, string productSku, int quantityChange, string reasonCode)
    {
        var currentHash = ComputeHash(warehouseCode, productSku, quantityChange, reasonCode);
        return entry.RequestHash == currentHash;
    }
}

public record IdempotencyEntry(
    object Response,
    int StatusCode,
    string RequestHash,
    DateTime Timestamp);
