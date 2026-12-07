namespace Lattice.Shared.DesignSystem.Components.Pagination.Models;

public sealed record PaginationPageItem(int? Page)
{
    public bool IsEllipsis => Page is null;

    public static PaginationPageItem Number(int page) => new(page);

    public static PaginationPageItem Ellipsis() => new((int?)null);
}