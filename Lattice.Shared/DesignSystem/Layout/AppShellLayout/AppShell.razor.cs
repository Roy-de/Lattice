using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.AppShellLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.AppShellLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "AppShell",
    Description = "Provides a structural shell for application content and navigation.",
    Category = "Layout",
    Icon = "panels-top-left")]
public partial class AppShell
{
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders content in the application shell header.")]
    public RenderFragment? Header { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders the application shell's sidebar content.")]
    public RenderFragment? Sidebar { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders the main application content.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders content in the application shell footer.")]
    public RenderFragment? Footer { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets whether the sidebar is open.")]
    public bool SidebarOpen { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Notifies when the sidebar open state changes.")]
    public EventCallback<bool> SidebarOpenChanged { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Displays the mobile sidebar as an overlay.")]
    public bool MobileSidebarOverlay { get; set; } = true;

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the accessible label for the sidebar.")]
    public string SidebarLabel { get; set; } = "Primary navigation";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the sidebar width.")]
    public string SidebarWidth { get; set; } = "260px";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the header height.")]
    public string HeaderHeight { get; set; } = "64px";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the footer height.")]
    public string? FooterHeight { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the application shell width.")]
    public string Width { get; set; } = "100%";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the application shell height.")]
    public string Height { get; set; } = "100dvh";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum application shell width.")]
    public string? MinWidth { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum application shell width.")]
    public string? MaxWidth { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum application shell height.")]
    public string? MinHeight { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum application shell height.")]
    public string? MaxHeight { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive shell options for small screens.")]
    public AppShellResponsiveOptions? Small { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive shell options for medium screens.")]
    public AppShellResponsiveOptions? Medium { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive shell options for large screens.")]
    public AppShellResponsiveOptions? Large { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive shell options for extra-large screens.")]
    public AppShellResponsiveOptions? ExtraLarge { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive shell options for extra-extra-large screens.")]
    public AppShellResponsiveOptions? ExtraExtraLarge { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Adds CSS classes to the application shell.")]
    public string? Class { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets inline CSS styles on the application shell.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [Lattice.SDUI.Registry.LatticeParameter("Passes unmatched attributes to the application shell root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass
    {
        get
        {
            var classes = new List<string>
            {
                "lattice-app-shell"
            };

            if (Sidebar is not null)
                classes.Add("lattice-app-shell-has-sidebar");

            if (MobileSidebarOverlay)
                classes.Add("lattice-app-shell-mobile-overlay");

            if (SidebarOpen)
                classes.Add("lattice-app-shell-sidebar-open");

            if (Header is null)
                classes.Add("lattice-app-shell-no-header");

            if (Footer is null)
                classes.Add("lattice-app-shell-no-footer");

            if (!string.IsNullOrWhiteSpace(Class))
                classes.Add(Class);

            return string.Join(" ", classes);
        }
    }

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--app-shell-sidebar-width", SidebarWidth);
            Add(styles, "--app-shell-header-height", HeaderHeight);
            Add(styles, "--app-shell-footer-height", FooterHeight);

            Add(styles, "--app-shell-width", Width);
            Add(styles, "--app-shell-height", Height);

            Add(styles, "--app-shell-min-width", MinWidth);
            Add(styles, "--app-shell-max-width", MaxWidth);

            Add(styles, "--app-shell-min-height", MinHeight);
            Add(styles, "--app-shell-max-height", MaxHeight);

            AddResponsive(styles, "sm", Small);
            AddResponsive(styles, "md", Medium);
            AddResponsive(styles, "lg", Large);
            AddResponsive(styles, "xl", ExtraLarge);
            AddResponsive(styles, "xxl", ExtraExtraLarge);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join(";", styles);
        }
    }

    public async Task ToggleSidebarAsync()
    {
        await SidebarOpenChanged.InvokeAsync(!SidebarOpen);
    }

    public async Task OpenSidebarAsync()
    {
        await SidebarOpenChanged.InvokeAsync(true);
    }

    public async Task CloseSidebarAsync()
    {
        await SidebarOpenChanged.InvokeAsync(false);
    }

    private void AddResponsive(
        ICollection<string> styles,
        string breakpoint,
        AppShellResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--app-shell-{breakpoint}-";

        Add(styles, prefix + "sidebar-width", options.SidebarWidth);
        Add(styles, prefix + "header-height", options.HeaderHeight);
        Add(styles, prefix + "footer-height", options.FooterHeight);
    }

    private static void Add(
        ICollection<string> styles,
        string property,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{property}:{value.Trim()}");
    }
}