using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Models;
using RaceDay.Web.Services;

namespace RaceDay.Web.Controllers
{
    /* Register, login and logout. All of the real work is done by the API. */
    public class AccountController : Controller
    {
        private readonly ApiClient _api;

        public AccountController(ApiClient api)
        {
            _api = api;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginForm());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginForm form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var result = await _api.PostAsync<AuthResponse>("api/auth/login", new { form.Email, form.Password });
            if (!result.Success || result.Data == null)
            {
                var message = result.StatusCode == 401 ? "Invalid email or password." : result.Error;
                ModelState.AddModelError(string.Empty, message ?? "Login failed. Please try again.");
                return View(form);
            }

            HttpContext.Session.SetInt32(SessionKeys.UserId, result.Data.UserId);
            HttpContext.Session.SetString(SessionKeys.Role, result.Data.Role);
            HttpContext.Session.SetString(SessionKeys.FullName, result.Data.FullName);

            if (result.Data.Role == Roles.Organiser)
            {
                return RedirectToAction("Dashboard", "Organiser");
            }
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterForm());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterForm form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var body = new
            {
                form.FullName,
                form.DateOfBirth,
                form.Email,
                form.Password,
                form.Role,
                form.PhoneNumber
            };

            var result = await _api.PostAsync<UserProfile>("api/auth/register", body);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Registration failed. Please try again.");
                return View(form);
            }

            TempData["Message"] = "Account created. You can log in now.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _api.PostAsync<object>("api/auth/logout");
            HttpContext.Session.Clear();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
