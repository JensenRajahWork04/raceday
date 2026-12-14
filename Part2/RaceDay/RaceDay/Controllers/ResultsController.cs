using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Auth;
using RaceDay.Data;
using RaceDay.Dtos;
using RaceDay.Models;

namespace RaceDay.Controllers
{
    /* Finish times and positions: captured by Organisers, viewed by Participants and the public. */
    [ApiController]
    public class ResultsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ResultsController(AppDbContext db)
        {
            _db = db;
        }

        /** <summary>Captures the finish time and position for a Participant's enrolment</summary> */
        [HttpPost("api/enrolments/{id:int}/result")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(ResultResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CaptureResult(int id, [FromBody] ResultRequest request)
        {
            var enrolment = await _db.Enrolments.Include(e => e.Event).FirstOrDefaultAsync(e => e.EnrolmentId == id);
            if (enrolment == null)
            {
                return NotFound(new { message = "Enrolment not found." });
            }

            /* Only the Organiser who owns the event may capture its results */
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (enrolment.Event.OrganiserId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            if (request.FinishPosition != null && request.TotalFinishers != null && request.FinishPosition > request.TotalFinishers)
            {
                return BadRequest(new { message = "FinishPosition cannot be greater than TotalFinishers." });
            }

            /* An enrolment has at most one result */
            bool exists = await _db.Results.AnyAsync(r => r.EnrolmentId == id);
            if (exists)
            {
                return Conflict(new { message = "A result has already been captured for this enrolment." });
            }

            var result = new Result
            {
                EnrolmentId = id,
                FinishTimeSeconds = request.FinishTimeSeconds,
                FinishPosition = request.FinishPosition,
                TotalFinishers = request.TotalFinishers,
                CapturedByUserId = userId
            };
            _db.Results.Add(result);
            await _db.SaveChangesAsync();

            var saved = await LoadResult(result.ResultId);
            return StatusCode(StatusCodes.Status201Created, ToResponse(saved!));
        }

        /** <summary>Corrects a previously captured result</summary> */
        [HttpPut("api/results/{id:int}")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(ResultResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateResult(int id, [FromBody] ResultRequest request)
        {
            var result = await LoadResult(id);
            if (result == null)
            {
                return NotFound(new { message = "Result not found." });
            }

            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (result.Enrolment.Event.OrganiserId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            if (request.FinishPosition != null && request.TotalFinishers != null && request.FinishPosition > request.TotalFinishers)
            {
                return BadRequest(new { message = "FinishPosition cannot be greater than TotalFinishers." });
            }

            result.FinishTimeSeconds = request.FinishTimeSeconds;
            result.FinishPosition = request.FinishPosition;
            result.TotalFinishers = request.TotalFinishers;
            await _db.SaveChangesAsync();
            return Ok(ToResponse(result));
        }

        /** <summary>Returns the logged-in Participant's own race result history</summary> */
        [HttpGet("api/users/me/results")]
        [SessionAuthorize(Roles.Participant)]
        [ProducesResponseType(typeof(List<ResultResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetMyResults()
        {
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            var list = await _db.Results
                .Include(r => r.Enrolment).ThenInclude(e => e.Participant)
                .Include(r => r.Enrolment).ThenInclude(e => e.Event)
                .Where(r => r.Enrolment.ParticipantId == userId)
                .OrderByDescending(r => r.CapturedAt)
                .ToListAsync();
            return Ok(list.Select(ToResponse).ToList());
        }

        /** <summary>Returns the published results for one event. Public</summary> */
        [HttpGet("api/events/{id:int}/results")]
        [ProducesResponseType(typeof(List<ResultResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetEventResults(int id)
        {
            bool eventExists = await _db.Events.AnyAsync(e => e.EventId == id);
            if (!eventExists)
            {
                return NotFound(new { message = "Event not found." });
            }

            var list = await _db.Results
                .Include(r => r.Enrolment).ThenInclude(e => e.Participant)
                .Include(r => r.Enrolment).ThenInclude(e => e.Event)
                .Where(r => r.Enrolment.EventId == id)
                .OrderBy(r => r.FinishPosition)
                .ToListAsync();
            return Ok(list.Select(ToResponse).ToList());
        }

        private Task<Result?> LoadResult(int resultId) =>
            _db.Results
                .Include(r => r.Enrolment).ThenInclude(e => e.Participant)
                .Include(r => r.Enrolment).ThenInclude(e => e.Event)
                .FirstOrDefaultAsync(r => r.ResultId == resultId);

        private static ResultResponse ToResponse(Result r) => new ResultResponse
        {
            ResultId = r.ResultId,
            EnrolmentId = r.EnrolmentId,
            EventId = r.Enrolment.EventId,
            EventName = r.Enrolment.Event.Name,
            ParticipantId = r.Enrolment.ParticipantId,
            ParticipantName = r.Enrolment.Participant.FullName,
            FinishTimeSeconds = r.FinishTimeSeconds,
            FinishPosition = r.FinishPosition,
            TotalFinishers = r.TotalFinishers,
            CapturedAt = r.CapturedAt
        };
    }
}
