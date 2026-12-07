using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Pagination.Models;

namespace Lattice.Shared.DesignSystem.Components.Pagination;

public partial class Pagination : ComponentBase
{
    [Parameter] public int CurrentPage { get; set; } = 1;

    [Parameter] public EventCallback<int> CurrentPageChanged { get; set; }

    [Parameter] public int TotalItems { get; set; }

    [Parameter] public int PageSize { get; set; } = 10;

    [Parameter] public EventCallback<int> PageSizeChanged { get; set; }

    [Parameter] public int[] PageSizeOptions { get; set; } = [10, 20, 50, 100];

    [Parameter] public int SiblingCount { get; set; } = 1;

    [Parameter] public int BoundaryCount { get; set; } = 1;

    [Parameter] public bool ShowFirstLast { get; set; } = true;

    [Parameter] public bool ShowPreviousNext { get; set; } = true;

    [Parameter] public bool ShowPageSize { get; set; }

    [Parameter] public bool ShowItemRange { get; set; } = true;

    [Parameter] public bool Disabled { get; set; }

    [Parameter] public bool FullWidth { get; set; }

    [Parameter] public PaginationDisplayMode DisplayMode { get; set; }
        = PaginationDisplayMode.Default;

    [Parameter] public PaginationSize Size { get; set; }
        = PaginationSize.Medium;

    [Parameter] public string? Class { get; set; }

    [Parameter] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private readonly string PageSizeSelectId =
        $"pagination-size-{Guid.NewGuid():N}";

    private int EffectivePageSize => Math.Max(1, PageSize);

    private int TotalPages =>
        TotalItems <= 0
            ? 0
            : (int)Math.Ceiling(TotalItems / (double)EffectivePageSize);

    private int EffectiveCurrentPage =>
        TotalPages == 0
            ? 0
            : Math.Clamp(CurrentPage, 1, TotalPages);

    private int StartItem =>
        TotalItems == 0
            ? 0
            : ((EffectiveCurrentPage - 1) * EffectivePageSize) + 1;

    private int EndItem =>
        TotalItems == 0
            ? 0
            : Math.Min(EffectiveCurrentPage * EffectivePageSize, TotalItems);

    private bool CanGoPrevious =>
        !Disabled && TotalPages > 0 && EffectiveCurrentPage > 1;

    private bool CanGoNext =>
        !Disabled && TotalPages > 0 && EffectiveCurrentPage < TotalPages;

    private IReadOnlyList<PaginationPageItem> VisiblePages =>
        PaginationState.GetVisiblePages(
            EffectiveCurrentPage,
            TotalPages,
            SiblingCount,
            BoundaryCount);

    private IEnumerable<int> EffectivePageSizeOptions
    {
        get
        {
            var options = (PageSizeOptions ?? [])
                .Where(size => size > 0)
                .Distinct()
                .OrderBy(size => size)
                .ToList();

            if (options.Count == 0)
                options.Add(EffectivePageSize);

            if (!options.Contains(EffectivePageSize))
                options.Add(EffectivePageSize);

            return options.OrderBy(size => size);
        }
    }

    private string RootClass
    {
        get
        {
            var classes = new List<string>
            {
                "pagination",
                $"pagination--{Size.ToString().ToLowerInvariant()}",
                $"pagination--{DisplayMode.ToString().ToLowerInvariant()}"
            };

            if (FullWidth)
                classes.Add("pagination--full-width");

            if (Disabled)
                classes.Add("pagination--disabled");

            if (!string.IsNullOrWhiteSpace(Class))
                classes.Add(Class);

            return string.Join(" ", classes);
        }
    }

    private string GetPageClass(int page)
    {
        return IsCurrentPage(page)
            ? "pagination__button pagination__page pagination__page--active"
            : "pagination__button pagination__page";
    }

    private bool IsCurrentPage(int page) =>
        page == EffectiveCurrentPage;

    private async Task GoToPageAsync(int page)
    {
        if (Disabled || TotalPages == 0)
            return;

        if (page < 1 || page > TotalPages)
            return;

        if (page == CurrentPage)
            return;

        await CurrentPageChanged.InvokeAsync(page);
    }

    private async Task HandlePageSizeChangedAsync(ChangeEventArgs args)
    {
        if (Disabled || args.Value is null)
            return;

        if (!int.TryParse(args.Value.ToString(), out var newPageSize))
            return;

        if (newPageSize <= 0 || newPageSize == PageSize)
            return;

        await PageSizeChanged.InvokeAsync(newPageSize);

        // Reset to the first page because the previous page
        // may no longer be valid with the new page size.
        if (CurrentPage != 1)
            await CurrentPageChanged.InvokeAsync(1);
    }
}