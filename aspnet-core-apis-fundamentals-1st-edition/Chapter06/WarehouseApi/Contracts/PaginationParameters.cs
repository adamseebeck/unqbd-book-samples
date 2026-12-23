namespace WarehouseApi.Contracts;

public record PaginationParameters(
    int PageNumber = 1,
    int PageSize = 10)
{
    public int Skip => (PageNumber - 1) * PageSize;
    public int Take => PageSize;

    public bool IsValid => PageNumber > 0 && PageSize > 0 && PageSize <= 100;
}
