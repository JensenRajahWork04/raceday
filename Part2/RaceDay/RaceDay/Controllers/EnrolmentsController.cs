using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Auth;
using RaceDay.Data;
using RaceDay.Dtos;
using RaceDay.Models;

namespace RaceDay.Controllers
{
    /* Participants entering events under a category; Organisers viewing who entered. */
    [ApiController]
    public class EnrolmentsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public EnrolmentsController(AppDbContext db)
        {
            _db = db;
        }

        /** <summary>Enrols the logged-in Participant into an event under a chosen category</summary> */
        [HttpPost("api/events/{eventId:int}/enrolments")]
        [SessionAuthorize(Roles.Participant)]
        [ProducesResponseType(typeof(EnrolmentResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Enrol(int eventId, [FromBody] EnrolRequest request)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.EventId == eventId);
            if (ev == null)
            {
                return NotFound(new { message = "Event not found." });
            }

            /* The category must belong to THIS event */
            var category = await _db.Categories.FirstOrDefaultAsync(c => c.CategoryId == request.CategoryId && c.EventId == eventId);
            if (category == null)
            {
                return BadRequest(new { message = "That category does not belong to this event." });
            }

            if (ev.EventDate < DateTime.Now)
            {
                return BadRequest(new { message = "This event has already taken place." });
            }

            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            var user = await _db.Users.FindAsync(userId);

            /* Age rules: only checked when the category has an age limit */
            if (category.MinAge != null || category.MaxAge != null)
            {
                if (user!.DateOfBirth == null)
                {
                    return BadRequest(new { message = "Add your date of birth to your profile to enter an age-restricted category." });
                }
                var dob = user.DateOfBirth.Value;
                var eventDay = DateOnly.FromDateTime(ev.EventDate);
                int age = eventDay.Year - dob.Year;
                if (dob.AddYears(age) > eventDay) age--; /* birthday not reached yet on race day */

                if ((category.MinAge != null && age < category.MinAge) ||
                    (category.MaxAge != null && age > category.MaxAge))
                {
                    return BadRequest(new { message = $"Your age on race day ({age}) is outside this category's range." });
                }
            }

            /* One enrolment per participant per event */
            bool alreadyIn = await _db.Enrolments.AnyAsync(e => e.ParticipantId == userId && e.EventId == eventId);
            if (alreadyIn)
            {
                return Conflict(new { message = "You are already enrolled in this event." });
            }

            var enrolment = new Enrolment
            {
                ParticipantId = userId,
                EventId = eventId,
                CategoryId = category.CategoryId,
                Status = EnrolmentStatuses.Pending /* the Organiser confirms it later */
            };
            _db.Enrolments.Add(enrolment);
            await _db.SaveChangesAsync();

            await _db.Entry(enrolment).Reference(e => e.Participant).LoadAsync();
            await _db.Entry(enrolment).Reference(e => e.Event).LoadAsync();
            await _db.Entry(enrolment).Reference(e => e.Category).LoadAsync();
            return StatusCode(StatusCodes.Status201Created, ToResponse(enrolment));
        }

        /** <summary>Returns all enrolments for an event owned by the logged-in Organiser</summary> */
        [HttpGet("api/events/{eventId:int}/enrolments")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(List<EnrolmentResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetEventEnrolments(int eventId)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.EventId == eventId);
            if (ev == null)
            {
                return NotFound(new { message = "Event not found." });
            }

            /* Only the event's own Organiser can see who entered */
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (ev.OrganiserId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            var list = await _db.Enrolments
                .Include(e => e.Participant).Include(e => e.Event).Include(e => e.Category)
                .Where(e => e.EventId == eventId)
                .OrderBy(e => e.EnrolmentDate)
                .ToListAsync();
            return Ok(list.Select(ToResponse).ToList());
        }

        /** <summary>Returns the logged-in Participant's own enrolments</summary> */
        [HttpGet("api/users/me/enrolments")]
        [SessionAuthorize(Roles.Participant)]
        [ProducesResponseType(typeof(List<EnrolmentResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetMyEnrolments()
        {
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            var list = await _db.Enrolments
                .Include(e => e.Participant).Include(e => e.Event).Include(e => e.Category)
                .Where(e => e.ParticipantId == userId)
                .OrderBy(e => e.Event.EventDate)
                .ToListAsync();
            return Ok(list.Select(ToResponse).ToList());
        }

        /** <summary>Cancels the logged-in Participant's own enrolment</summary> */
        [HttpDelete("api/enrolments/{id:int}")]
        [SessionAuthorize(Roles.Participant)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CancelEnrolment(int id)
        {
            var enrolment = await _db.Enrolments.FirstOrDefaultAsync(e => e.EnrolmentId == id);
            if (enrolment == null)
            {
                return NotFound(new { message = "Enrolment not found." });
            }

            /* Participants can only cancel their OWN enrolment */
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (enrolment.ParticipantId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            /* A recorded result must not vanish silently */
            bool hasResult = await _db.Results.AnyAsync(r => r.EnrolmentId == id);
            if (hasResult)
            {
                return Conflict(new { message = "A result has already been captured for this enrolment." });
            }

            _db.Enrolments.Remove(enrolment);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        /** <summary>Lets the owning Organiser set an enrolment's status (Pending, Confirmed or Cancelled)</summary> */
        [HttpPut("api/enrolments/{id:int}/status")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(EnrolmentResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateEnrolmentStatusRequest request)
        {
            if (!EnrolmentStatuses.IsValid(request.Status))
            {
                return BadRequest(new { message = "Status must be Pending, Confirmed or Cancelled." });
            }

            var enrolment = await _db.Enrolments
                .Include(e => e.Participant).Include(e => e.Event).Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.EnrolmentId == id);
            if (enrolment == null)
            {
                return NotFound(new { message = "Enrolment not found." });
            }

            /* Only the Organiser who owns the event may change who is confirmed */
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (enrolment.Event.OrganiserId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            enrolment.Status = request.Status;
            await _db.SaveChangesAsync();
            return Ok(ToResponse(enrolment));
        }

        private static EnrolmentResponse ToResponse(Enrolment e) => new EnrolmentResponse
        {
            EnrolmentId = e.EnrolmentId,
            ParticipantId = e.ParticipantId,
            ParticipantName = e.Participant.FullName,
            EventId = e.EventId,
            EventName = e.Event.Name,
            CategoryId = e.CategoryId,
            CategoryName = e.Category.Name,
            EnrolmentDate = e.EnrolmentDate,
            Status = e.Status
        };

    }
}
