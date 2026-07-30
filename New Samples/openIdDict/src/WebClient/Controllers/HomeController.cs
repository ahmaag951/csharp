using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebClient.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    [Authorize]
    public async Task<IActionResult> Protected()
    {
        ViewBag.AccessToken = await HttpContext.GetTokenAsync("access_token");
        ViewBag.IdToken     = await HttpContext.GetTokenAsync("id_token");
        return View();
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index");
    }
}
