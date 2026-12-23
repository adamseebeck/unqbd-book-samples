using ECommerceApp.Core.DTOs;

namespace ECommerceApp.Core.Interfaces;

public interface IReviewService
{
    Task<IReadOnlyList<ReviewDto>> GetByProductIdAsync(int productId);
    Task<ReviewDto> CreateAsync(int productId, ReviewDto dto);
}
