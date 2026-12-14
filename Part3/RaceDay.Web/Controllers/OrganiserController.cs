using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Filters;
using RaceDay.Web.Models;
using RaceDay.Web.Services;

namespace RaceDay.Web.Controllers
{
    /* Organiser-only pages. Every read and write goes through the API, which also checks
       that the event belongs to the logged-in organiser. */
    [RoleAuthorize(Roles.Organiser)]
    public class OrganiserController : RaceDayController
    {
        private static readonly string[] Statuses = { "Pending", "Confirmed", "Cancelled" };

        public OrganiserController(ApiClient api) : base(api)
        {
        }

        /* ---------- Dashboard ---------- */

        public async Task<IActionResult> Dashboard()
        {
            var events = await OwnEventsAsync();
            if (events.StatusCode == 401)
            {
                return SessionExpired();
            }
            if (!events.Success)
            {
                return View(new DashboardPage { Error = events.Error });
            }

            var page = new DashboardPage();
            foreach (var e in events.Data!)
            {
                var enrolments = await Api.GetAsync<List<EnrolmentItem>>($"api/events/{e.EventId}/enrolments");
                var list = enrolments.Success ? enrolments.Data ?? new List<EnrolmentItem>() : new List<EnrolmentItem>();
                page.Rows.Add(new DashboardRow
                {
                    Event = e,
                    Total = list.Count,
                    Pending = list.Count(x => x.Status == "Pending"),
                    Confirmed = list.Count(x => x.Status == "Confirmed")
                });
            }

            var upcoming = events.Data!.Where(e => e.EventDate >= DateTime.Now).OrderBy(e => e.EventDate).ToList();
            page.TotalEvents = events.Data!.Count;
            page.UpcomingEvents = upcoming.Count;
            page.TotalEnrolments = page.Rows.Sum(r => r.Total);
            page.NextEventDate = upcoming.FirstOrDefault()?.EventDate;
            return View(page);
        }

        /* ---------- Events ---------- */

        public async Task<IActionResult> Events()
        {
            var events = await OwnEventsAsync();
            if (events.StatusCode == 401)
            {
                return SessionExpired();
            }

            return View(new ListPage<EventItem>
            {
                Items = events.Data ?? new List<EventItem>(),
                Error = events.Success ? null : events.Error
            });
        }

        [HttpGet]
        public async Task<IActionResult> NewEvent()
        {
            return await EventFormView(new EventForm { EventDate = DateTime.Now.Date.AddDays(30).AddHours(7) }, null);
        }

        [HttpGet]
        public async Task<IActionResult> EditEvent(int id)
        {
            var result = await Api.GetAsync<EventDetail>($"api/events/{id}");
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Error ?? "That event could not be loaded.";
                return RedirectToAction(nameof(Events));
            }
            if (result.Data.OrganiserId != CurrentUserId)
            {
                TempData["Error"] = "You can only edit your own events.";
                return RedirectToAction(nameof(Events));
            }

            var form = new EventForm
            {
                EventId = result.Data.EventId,
                Name = result.Data.Name,
                Description = result.Data.Description,
                EventDate = result.Data.EventDate,
                Location = result.Data.Location,
                DistanceKm = result.Data.DistanceKm,
                EventTypeId = result.Data.EventTypeId
            };
            return await EventFormView(form, result.Data.BannerImageUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveEvent([Bind(Prefix = "Form")] EventForm form)
        {
            if (form.Banner != null)
            {
                var problem = CheckImage(form.Banner);
                if (problem != null)
                {
                    ModelState.AddModelError("Form.Banner", problem);
                }
            }
            if (!ModelState.IsValid)
            {
                return await EventFormView(form, null);
            }

            var body = new { form.Name, form.Description, form.EventDate, form.Location, form.DistanceKm, form.EventTypeId };
            var saved = form.EventId == null
                ? await Api.PostAsync<EventItem>("api/events", body)
                : await Api.PutAsync<EventItem>($"api/events/{form.EventId}", body);

            if (saved.StatusCode == 401)
            {
                return SessionExpired();
            }
            if (!saved.Success)
            {
                ModelState.AddModelError(string.Empty, saved.Error ?? "The event could not be saved.");
                return await EventFormView(form, null);
            }

            var eventId = form.EventId ?? saved.Data?.EventId ?? 0;
            if (form.Banner != null && eventId > 0)
            {
                var upload = await Api.UploadAsync<object>($"api/events/{eventId}/banner", form.Banner);
                if (!upload.Success)
                {
                    TempData["Error"] = "The event was saved, but the banner could not be uploaded: " + upload.Error;
                    return RedirectToAction(nameof(Events));
                }
            }

            TempData["Message"] = form.EventId == null ? "Event created." : "Event updated.";
            return RedirectToAction(nameof(Events));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var result = await Api.DeleteAsync($"api/events/{id}");
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            if (result.Success)
            {
                TempData["Message"] = "Event deleted.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
            return RedirectToAction(nameof(Events));
        }

        /* ---------- Categories ---------- */

        public async Task<IActionResult> Categories(int? eventId)
        {
            var events = await OwnEventsAsync();
            if (events.StatusCode == 401)
            {
                return SessionExpired();
            }

            return await CategoriesView(events, eventId, new CategoryForm());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory([Bind(Prefix = "Form")] CategoryForm form)
        {
            if (!ModelState.IsValid)
            {
                var events = await OwnEventsAsync();
                return await CategoriesView(events, form.EventId, form);
            }

            var result = await Api.PostAsync<CategoryItem>($"api/events/{form.EventId}/categories",
                new { form.Name, form.MinAge, form.MaxAge, form.DistanceKm });
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            if (result.Success)
            {
                TempData["Message"] = "Category added.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
            return RedirectToAction(nameof(Categories), new { eventId = form.EventId });
        }

        [HttpGet]
        public async Task<IActionResult> EditCategory(int eventId, int id)
        {
            var result = await Api.GetAsync<List<CategoryItem>>($"api/events/{eventId}/categories");
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            var category = result.Data?.FirstOrDefault(c => c.CategoryId == id);
            if (category == null)
            {
                TempData["Error"] = result.Error ?? "That category could not be found.";
                return RedirectToAction(nameof(Categories), new { eventId });
            }

            return View(new CategoryForm
            {
                CategoryId = category.CategoryId,
                EventId = eventId,
                Name = category.Name,
                MinAge = category.MinAge,
                MaxAge = category.MaxAge,
                DistanceKm = category.DistanceKm
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCategory(CategoryForm form)
        {
            if (!ModelState.IsValid || form.CategoryId == null)
            {
                return View("EditCategory", form);
            }

            var result = await Api.PutAsync<CategoryItem>($"api/categories/{form.CategoryId}",
                new { form.Name, form.MinAge, form.MaxAge, form.DistanceKm });
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "The category could not be updated.");
                return View("EditCategory", form);
            }

            TempData["Message"] = "Category updated.";
            return RedirectToAction(nameof(Categories), new { eventId = form.EventId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id, int eventId)
        {
            var result = await Api.DeleteAsync($"api/categories/{id}");
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            if (result.Success)
            {
                TempData["Message"] = "Category removed.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
            return RedirectToAction(nameof(Categories), new { eventId });
        }

        /* ---------- Enrolments ---------- */

        public async Task<IActionResult> Enrolments(int? eventId)
        {
            var events = await OwnEventsAsync();
            if (events.StatusCode == 401)
            {
                return SessionExpired();
            }

            var page = new EnrolmentsPage { Picker = Picker(events.Data, eventId, nameof(Enrolments)) };
            if (!events.Success)
            {
                page.Error = events.Error;
            }
            else if (page.Picker.SelectedEventId != null)
            {
                var result = await Api.GetAsync<List<EnrolmentItem>>($"api/events/{page.Picker.SelectedEventId}/enrolments");
                if (result.StatusCode == 401)
                {
                    return SessionExpired();
                }
                page.Items = result.Data ?? new List<EnrolmentItem>();
                page.Error = result.Success ? null : result.Error;
            }
            return View(page);
        }

        /* Needs the status endpoint added to the API: PUT api/enrolments/{id}/status with { status }. */
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetEnrolmentStatus(int id, int eventId, string status)
        {
            if (!Statuses.Contains(status))
            {
                TempData["Error"] = "Please choose a valid status.";
                return RedirectToAction(nameof(Enrolments), new { eventId });
            }

            var result = await Api.PutAsync<EnrolmentItem>($"api/enrolments/{id}/status", new { status });
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            if (result.Success)
            {
                TempData["Message"] = "Enrolment status updated.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
            return RedirectToAction(nameof(Enrolments), new { eventId });
        }

        /* ---------- Results ---------- */

        public async Task<IActionResult> Results(int? eventId)
        {
            var events = await OwnEventsAsync();
            if (events.StatusCode == 401)
            {
                return SessionExpired();
            }

            var page = new ResultsPage { Picker = Picker(events.Data, eventId, nameof(Results)) };
            if (!events.Success)
            {
                page.Error = events.Error;
            }
            else if (page.Picker.SelectedEventId != null)
            {
                var id = page.Picker.SelectedEventId;
                var enrolments = await Api.GetAsync<List<EnrolmentItem>>($"api/events/{id}/enrolments");
                if (enrolments.StatusCode == 401)
                {
                    return SessionExpired();
                }

                var results = await Api.GetAsync<List<ResultItem>>($"api/events/{id}/results");
                var byEnrolment = (results.Data ?? new List<ResultItem>())
                    .GroupBy(r => r.EnrolmentId)
                    .ToDictionary(g => g.Key, g => g.First());

                page.Rows = (enrolments.Data ?? new List<EnrolmentItem>())
                    .Where(e => e.Status == "Confirmed")
                    .OrderBy(e => e.ParticipantName)
                    .Select(e => new ResultEntryRow
                    {
                        Enrolment = e,
                        Result = byEnrolment.TryGetValue(e.EnrolmentId, out var r) ? r : null
                    })
                    .ToList();
                page.Error = enrolments.Success ? null : enrolments.Error;
            }
            return View(page);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveResult(int eventId, int enrolmentId, int? resultId, string finishTime, int finishPosition, int totalFinishers)
        {
            if (!Format.TryParseDuration(finishTime, out var seconds))
            {
                TempData["Error"] = "Enter the finish time as h:mm:ss or mm:ss, for example 1:05:32 or 48:20.";
                return RedirectToAction(nameof(Results), new { eventId });
            }
            if (finishPosition < 1 || totalFinishers < finishPosition)
            {
                TempData["Error"] = "Position must be at least 1 and cannot be higher than the number of finishers.";
                return RedirectToAction(nameof(Results), new { eventId });
            }

            var body = new { finishTimeSeconds = seconds, finishPosition, totalFinishers };
            var result = resultId == null
                ? await Api.PostAsync<ResultItem>($"api/enrolments/{enrolmentId}/result", body)
                : await Api.PutAsync<ResultItem>($"api/results/{resultId}", body);
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            if (result.Success)
            {
                TempData["Message"] = "Result saved.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
            return RedirectToAction(nameof(Results), new { eventId });
        }

        /* ---------- Helpers ---------- */

        /* The API has no "my events" route, so the full list is filtered to this organiser. */
        private async Task<ApiResult<List<EventItem>>> OwnEventsAsync()
        {
            var all = await Api.GetAsync<List<EventItem>>("api/events");
            if (!all.Success)
            {
                return all;
            }

            var mine = (all.Data ?? new List<EventItem>())
                .Where(e => e.OrganiserId == CurrentUserId)
                .OrderBy(e => e.EventDate)
                .ToList();
            return new ApiResult<List<EventItem>> { Success = true, StatusCode = all.StatusCode, Data = mine };
        }

        private static EventPickerModel Picker(List<EventItem>? events, int? eventId, string action)
        {
            var list = events ?? new List<EventItem>();
            var selected = list.Any(e => e.EventId == eventId) ? eventId : list.FirstOrDefault()?.EventId;
            return new EventPickerModel { Events = list, SelectedEventId = selected, Action = action };
        }

        private async Task<IActionResult> EventFormView(EventForm form, string? currentBanner)
        {
            var types = await Api.GetAsync<List<EventTypeItem>>("api/event-types");
            return View("EventEdit", new EventFormPage
            {
                Form = form,
                Types = types.Data ?? new List<EventTypeItem>(),
                CurrentBannerUrl = Api.PublicUrl(currentBanner)
            });
        }

        private async Task<IActionResult> CategoriesView(ApiResult<List<EventItem>> events, int? eventId, CategoryForm form)
        {
            var page = new CategoriesPage { Picker = Picker(events.Data, eventId, nameof(Categories)), Form = form };
            if (!events.Success)
            {
                page.Error = events.Error;
            }
            else if (page.Picker.SelectedEventId != null)
            {
                var result = await Api.GetAsync<List<CategoryItem>>($"api/events/{page.Picker.SelectedEventId}/categories");
                if (result.StatusCode == 401)
                {
                    return SessionExpired();
                }
                page.Categories = result.Data ?? new List<CategoryItem>();
                page.Error = result.Success ? null : result.Error;
                page.Form.EventId = page.Picker.SelectedEventId.Value;
            }
            return View("Categories", page);
        }
    }
}
