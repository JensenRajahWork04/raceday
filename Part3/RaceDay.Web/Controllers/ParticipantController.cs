using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Filters;
using RaceDay.Web.Models;
using RaceDay.Web.Services;

namespace RaceDay.Web.Controllers
{
    /* Participant-only pages: enrol, my enrolments, my results and profile. */
    [RoleAuthorize(Roles.Participant)]
    public class ParticipantController : RaceDayController
    {
        public ParticipantController(ApiClient api) : base(api)
        {
        }

        public async Task<IActionResult> MyEnrolments()
        {
            var result = await Api.GetAsync<List<EnrolmentItem>>("api/users/me/enrolments");
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            var page = new ListPage<EnrolmentItem>
            {
                Items = (result.Data ?? new List<EnrolmentItem>()).OrderByDescending(e => e.EnrolmentDate).ToList(),
                Error = result.Success ? null : result.Error
            };
            return View(page);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Enrol(int eventId, int categoryId)
        {
            var result = await Api.PostAsync<EnrolmentItem>($"api/events/{eventId}/enrolments", new { categoryId });
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            if (result.Success)
            {
                TempData["Message"] = "You are entered. Check My enrolments for your status.";
                return RedirectToAction(nameof(MyEnrolments));
            }

            TempData["Error"] = result.Error;
            return RedirectToAction("Details", "Home", new { id = eventId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await Api.DeleteAsync($"api/enrolments/{id}");
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            if (result.Success)
            {
                TempData["Message"] = "Your enrolment was cancelled.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
            return RedirectToAction(nameof(MyEnrolments));
        }

        /* The results call returns names and times. Date and category are filled in from the
           participant's own enrolments and the event list when the API does not include them. */
        public async Task<IActionResult> MyResults()
        {
            var results = await Api.GetAsync<List<ResultItem>>("api/users/me/results");
            if (results.StatusCode == 401)
            {
                return SessionExpired();
            }
            if (!results.Success)
            {
                return View(new ListPage<ResultRow> { Error = results.Error });
            }

            var enrolments = await Api.GetAsync<List<EnrolmentItem>>("api/users/me/enrolments");
            var events = await Api.GetAsync<List<EventItem>>("api/events");
            var categoryByEnrolment = (enrolments.Data ?? new List<EnrolmentItem>())
                .ToDictionary(e => e.EnrolmentId, e => e.CategoryName);
            var dateByEvent = (events.Data ?? new List<EventItem>())
                .ToDictionary(e => e.EventId, e => e.EventDate);

            var rows = (results.Data ?? new List<ResultItem>()).Select(r => new ResultRow
            {
                EventName = r.EventName,
                EventDate = r.EventDate ?? (dateByEvent.TryGetValue(r.EventId, out var date) ? (DateTime?)date : null),
                CategoryName = r.CategoryName ?? (categoryByEnrolment.TryGetValue(r.EnrolmentId, out var cat) ? cat : null),
                FinishTimeSeconds = r.FinishTimeSeconds,
                FinishPosition = r.FinishPosition,
                TotalFinishers = r.TotalFinishers
            }).OrderByDescending(r => r.EventDate).ToList();

            return View(new ListPage<ResultRow> { Items = rows });
        }

        public async Task<IActionResult> Profile()
        {
            var result = await Api.GetAsync<UserProfile>("api/users/me");
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }
            if (!result.Success || result.Data == null)
            {
                TempData["Error"] = result.Error ?? "Your profile could not be loaded.";
                return RedirectToAction("Index", "Home");
            }

            return View(ToPage(result.Data, null));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Form")] ProfileForm form)
        {
            if (!ModelState.IsValid)
            {
                return await ReloadProfile(form);
            }

            var result = await Api.PutAsync<UserProfile>("api/users/me", new { form.FullName, form.PhoneNumber, form.DateOfBirth });
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Your profile could not be updated.");
                return await ReloadProfile(form);
            }

            HttpContext.Session.SetString(SessionKeys.FullName, form.FullName);
            TempData["Message"] = "Profile updated.";
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadPicture(IFormFile? file)
        {
            if (file == null)
            {
                TempData["Error"] = "Please choose an image first.";
                return RedirectToAction(nameof(Profile));
            }

            var problem = CheckImage(file);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToAction(nameof(Profile));
            }

            var result = await Api.UploadAsync<object>("api/users/me/profile-picture", file);
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }

            if (result.Success)
            {
                TempData["Message"] = "Profile picture updated.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
            return RedirectToAction(nameof(Profile));
        }

        private async Task<IActionResult> ReloadProfile(ProfileForm form)
        {
            var result = await Api.GetAsync<UserProfile>("api/users/me");
            if (result.StatusCode == 401)
            {
                return SessionExpired();
            }
            return View("Profile", ToPage(result.Data ?? new UserProfile(), form));
        }

        private ProfilePage ToPage(UserProfile profile, ProfileForm? form)
        {
            return new ProfilePage
            {
                Email = profile.Email,
                Role = profile.Role,
                PictureUrl = Api.PublicUrl(profile.ProfilePictureUrl),
                Form = form ?? new ProfileForm
                {
                    FullName = profile.FullName,
                    PhoneNumber = profile.PhoneNumber,
                    DateOfBirth = profile.DateOfBirth
                }
            };
        }
    }
}
