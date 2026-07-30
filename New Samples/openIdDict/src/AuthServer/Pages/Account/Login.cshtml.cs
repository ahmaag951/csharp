using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace AuthServer.Pages.Account;

public class LoginModel : PageModel
{
    [BindProperty] public string  Username     { get; set; } = string.Empty;
    [BindProperty] public string  Password     { get; set; } = string.Empty;
    [BindProperty] public string? ReturnUrl    { get; set; }

    public string? ErrorMessage { get; private set; }

    // Hardcoded demo users: username -> (password, email)
    private static readonly Dictionary<string, (string Password, string Email)> Users = new()
    {
        ["alice"] = ("password", "alice@example.com"),
        ["bob"]   = ("password", "bob@example.com")
    };

    public void OnGet(string? returnUrl) => ReturnUrl = returnUrl;

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Users.TryGetValue(Username.ToLowerInvariant(), out var user) || user.Password != Password)
        {
            ErrorMessage = "Invalid username or password.";
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Username.ToLowerInvariant()),
            new(ClaimTypes.Name,           Username),
            new(ClaimTypes.Email,          user.Email)
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
        await HttpContext.SignInAsync("Cookies", principal);

        // LocalRedirect prevents open-redirect attacks
        return LocalRedirect(ReturnUrl ?? "/");
    }
}
