using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Lattice.Shared.Pages;

public partial class LoginPage : ComponentBase
{
    
    private LoginCredentials Credentials { get; set; } = new();

    private bool RememberMe { get; set; }

    private bool IsSubmitting { get; set; }

    private string? ErrorMessage { get; set; }

    private const string DemoEmail = "admin@lattice.dev";

    private const string DemoPassword = "Lattice@123";

    private async Task HandleLogin(EditContext context)
    {
        if (IsSubmitting)
            return;

        ErrorMessage = null;

        IsSubmitting = true;

        try
        {
            await Task.Yield();

            var email = Credentials.Email?.Trim();

            var password = Credentials.Password;

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ErrorMessage = "Please enter your email and password.";
                return;
            }

            if (!string.Equals(
                    email,
                    DemoEmail,
                    StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(
                    password,
                    DemoPassword,
                    StringComparison.Ordinal))
            {
                ErrorMessage = "Invalid email or password.";
                return;
            }

            Navigation.NavigateTo("/designer");
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    private sealed class LoginCredentials
    {
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}