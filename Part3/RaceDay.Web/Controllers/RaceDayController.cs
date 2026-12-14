using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Services;

namespace RaceDay.Web.Controllers
{
    /* Shared helpers for the role-protected controllers. */
    public abstract class RaceDayController : Controller
    {
        private const long MaxImageBytes = 2 * 1024 * 1024; /* same limit as the API */
        private static readonly string[] ImageTypes = { "image/jpeg", "image/png", "image/webp" };

        protected RaceDayController(ApiClient api)
        {
            Api = api;
        }

        protected ApiClient Api { get; }

        protected int CurrentUserId => HttpContext.Session.GetInt32(SessionKeys.UserId) ?? 0;

        /* The API session can be lost (for example after an API restart). ApiClient has already cleared
           the MVC session at that point, so the user is sent back to log in again. */
        protected IActionResult SessionExpired()
        {
            TempData["Error"] = "Your session has expired. Please log in again.";
            return RedirectToAction("Login", "Account");
        }

        /* Returns an error message for a bad upload, or null when the file is fine. */
        protected static string? CheckImage(IFormFile file)
        {
            if (file.Length == 0)
            {
                return "The chosen file is empty.";
            }
            if (file.Length > MaxImageBytes)
            {
                return "The image must be 2 MB or smaller.";
            }
            if (!ImageTypes.Contains(file.ContentType))
            {
                return "Only JPG, PNG or WEBP images are allowed.";
            }
            return null;
        }
    }
}
