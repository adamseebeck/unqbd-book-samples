using System.Collections.Concurrent;
using ECommerceApp.Core.DTOs;
using ECommerceApp.Core.Interfaces;

namespace ECommerceApp.Core.Services;

public class ReviewService : IReviewService
{
    private readonly ConcurrentDictionary<int, ConcurrentQueue<ReviewDto>> _reviews = new();

    public Task<IReadOnlyList<ReviewDto>> GetByProductIdAsync(int productId) =>
        Task.FromResult<IReadOnlyList<ReviewDto>>(
            _reviews.TryGetValue(productId, out var reviews) ? reviews.ToList() : []);

    public Task<ReviewDto> CreateAsync(int productId, ReviewDto dto)
    {
        _reviews.GetOrAdd(productId, _ => new()).Enqueue(dto);
        return Task.FromResult(dto);
    }
}
