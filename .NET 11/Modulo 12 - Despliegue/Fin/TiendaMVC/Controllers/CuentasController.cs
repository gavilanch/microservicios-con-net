using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TiendaMVC.Controllers;

public class CuentasController : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Registrarse()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return Challenge(
            new OpenIdConnectChallengeProperties
            {
                Prompt = "create",
                RedirectUri = Url.Action("Index", "Home")
            },
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult IniciarSesion()
    {
        return Challenge(
            new AuthenticationProperties
            {
                RedirectUri = Url.Action(
                    "Index", "Home")
            },
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public IActionResult CerrarSesion()
    {
        return SignOut(
            new AuthenticationProperties
            {
                RedirectUri = Url.Action(
                    "Index", "Home")
            },
            CookieAuthenticationDefaults.AuthenticationScheme,
            OpenIdConnectDefaults.AuthenticationScheme);
    }
}

