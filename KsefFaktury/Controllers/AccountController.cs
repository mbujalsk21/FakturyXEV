using KsefFaktury.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KsefFaktury.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (model.Username.Trim() != "ksiegowa")
            {
                ModelState.AddModelError("", "Błędna nazwa użytkownika lub hasło.");
                return View(model);
            }

            var hasher = new PasswordHasher<object>();

            string oficjalneHaslo = "Ksiegowa_KSeF_2026#";
            string wygenerowanyIdealnyHash = hasher.HashPassword(null!, oficjalneHaslo);

            var wynikWeryfikacji = hasher.VerifyHashedPassword(null!, wygenerowanyIdealnyHash, model.Password);

            if (wynikWeryfikacji == PasswordVerificationResult.Success)
            {
                var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, model.Username),
            new Claim(ClaimTypes.Role, "Ksiegowosc")
        };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Błędna nazwa użytkownika lub hasło.");
            return View(model);
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }
    }
}