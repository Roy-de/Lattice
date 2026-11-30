namespace Lattice.Shared.Navigation;

public interface IInAppBrowserService
{
    Task OpenAsync(string url);
}