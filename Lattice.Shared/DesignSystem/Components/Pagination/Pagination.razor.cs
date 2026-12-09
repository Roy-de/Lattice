using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Pagination.Models;

namespace Lattice.Shared.DesignSystem.Components.Pagination;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Pagination",
    Description = "Navigates through a sequence of pages.",
    Category = "Navigation",
    Icon = "chevrons-left-right")]
public partial class Pagination : LatticeComponentBase
{
    [Parameter, LatticeParameter("Sets the current page number.")] public int CurrentPage { get; set; } = 1;

    [Parameter, LatticeParameter("Notifies when the current page changes.")] public EventCallback<int> CurrentPageChanged { get; set; }

    [Parameter, LatticeParameter("Sets the total number of items across all pages.")] public int TotalItems { get; set; }

    [Parameter, LatticeParameter("Sets the number of items displayed per page.")] public int PageSize { get; set; } = 10;

    [Parameter, LatticeParameter("Notifies when the page size changes.")] public EventCallback<int> PageSizeChanged { get; set; }

    [Parameter, LatticeParameter("Provides the available page sizes.")] public int[] PageSizeOptions { get; set; } = [10, 20, 50, 100];

    [Parameter, LatticeParameter("Sets the number of page links shown beside the current page.")] public int SiblingCount { get; set; } = 1;

    [Parameter, LatticeParameter("Sets the number of page links shown at each end of the range.")] public int BoundaryCount { get; set; } = 1;

    [Parameter, LatticeParameter("Determines whether first-page and last-page controls are shown.")] public bool ShowFirstLast { get; set; } = true;

    [Parameter, LatticeParameter("Determines whether previous-page and next-page controls are shown.")] public bool ShowPreviousNext { get; set; } = true;

    [Parameter, LatticeParameter("Determines whether the page-size selector is shown.")] public bool ShowPageSize { get; set; }

    [Parameter, LatticeParameter("Determines whether the current item range is shown.")] public bool ShowItemRange { get; set; } = true;

    [Parameter, LatticeParameter("Prevents pagination controls from being used.")] public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Makes the pagination component fill its available width.")] public bool FullWidth { get; set; }

    [Parameter, LatticeParameter("Sets which pagination controls are displayed.")] public PaginationDisplayMode DisplayMode { get; set; }
        = PaginationDisplayMode.Default;

    [Parameter, LatticeParameter("Sets the pagination control size.")] public PaginationSize Size { get; set; }
        = PaginationSize.Medium;

    [Parameter, LatticeParameter("Adds CSS classes to the pagination root element.")] public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the pagination root element.")] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the pagination root element.")]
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