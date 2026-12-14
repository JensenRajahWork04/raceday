using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Models;
using RaceDay.Web.Services;

namespace RaceDay.Web.Controllers
{
    /* Public pages: upcoming events with filters, and the event detail page. */
    public class HomeController : Controller
    {
        private readonly ApiClient _api;

        public HomeController(ApiClient api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index(int? eventTypeId, string? location, DateOnly? date)
        {
            var query = new List<string>();
            if (eventTypeId != null)
            {
                query.Add($"eventTypeId={eventTypeId}");
            }
            if (!string.IsNullOrWhiteSpace(location))
            {
                query.Add($"location={Uri.EscapeDataString(location)}");
            }
            if (date != null)
            {
                query.Add($"date={date:yyyy-MM-dd}");
            }

            var url = "api/events" + (query.Count > 0 ? "?" + string.Join("&", query) : string.Empty);
            var events = await _api.GetAsync<List<EventItem>>(url);
            var types = await _api.GetAsync<List<EventTypeItem>>("api/event-types");

            var model = new EventListViewModel
            {
                EventTypeId = eventTypeId,
                Location = location,
                Date = date,
                EventTypes = types.Data ?? new List<EventTypeItem>(),
                Events = (events.Data ?? new List<EventItem>())
                    .Where(e => e.EventDate >= DateTime.Now)
                    .OrderBy(e => e.EventDate)
                    .ToList(),
                Error = events.Success ? null : events.Error
            };

            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var result = await _api.GetAsync<EventDetail>($"api/events/{id}");
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Error ?? "That event could not be loaded.";
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
