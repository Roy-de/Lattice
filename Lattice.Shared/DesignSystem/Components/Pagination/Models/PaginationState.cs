namespace Lattice.Shared.DesignSystem.Components.Pagination.Models;

public static class PaginationState
{
    public static IReadOnlyList<PaginationPageItem> GetVisiblePages(
        int currentPage,
        int totalPages,
        int siblingCount = 1,
        int boundaryCount = 1)
    {
        if (totalPages <= 0)
            return [];

        currentPage = Math.Clamp(currentPage, 1, totalPages);
        siblingCount = Math.Max(0, siblingCount);
        boundaryCount = Math.Max(0, boundaryCount);

        var pages = new SortedSet<int>();

        // Pages at the beginning.
        for (var page = 1; page <= Math.Min(boundaryCount, totalPages); page++)
            pages.Add(page);

        // Pages surrounding the current page.
        var siblingStart = Math.Max(1, currentPage - siblingCount);
        var siblingEnd = Math.Min(totalPages, currentPage + siblingCount);

        for (var page = siblingStart; page <= siblingEnd; page++)
            pages.Add(page);

        // Pages at the end.
        var boundaryStart = Math.Max(1, totalPages - boundaryCount + 1);

        for (var page = boundaryStart; page <= totalPages; page++)
            pages.Add(page);

        var result = new List<PaginationPageItem>();
        var previousPage = 0;

        foreach (var page in pages)
        {
            var gap = page - previousPage;

            if (gap == 2)
            {
                // Only one page is missing. Show it instead of an ellipsis.
                result.Add(PaginationPageItem.Number(previousPage + 1));
            }
            else if (gap > 2)
            {
                result.Add(PaginationPageItem.Ellipsis());
            }

            result.Add(PaginationPageItem.Number(page));
            previousPage = page;
        }

        return result;
    }
}