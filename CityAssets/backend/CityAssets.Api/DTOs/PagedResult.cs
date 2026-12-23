namespace CityAssets.Api.DTOs;

/// <summary>One page of a server-side paged list. Use it for every list that can grow (users, assets, work orders...).</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
