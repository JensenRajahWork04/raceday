using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Auth;
using RaceDay.Data;
using RaceDay.Dtos;
using RaceDay.Models;

namespace RaceDay.Controllers
{
    /* Sponsor companies, and the sponsorship deals that attach them to events. */
    [ApiController]
    public class SponsorsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public SponsorsController(AppDbContext db)
        {
            _db = db;
        }

        /** <summary>Lists all sponsor companies. Public</summary> */
        [HttpGet("api/sponsors")]
        [ProducesResponseType(typeof(List<SponsorResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSponsors()
        {
            var list = await _db.Sponsors.OrderBy(s => s.Name).ToListAsync();
            return Ok(list.Select(ToResponse).ToList());
        }

        /** <summary>Registers a new sponsor company</summary> */
        [HttpPost("api/sponsors")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(SponsorResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> CreateSponsor([FromBody] SponsorRequest request)
        {
            /* Sponsor names are unique */
            bool nameTaken = await _db.Sponsors.AnyAsync(s => s.Name == request.Name);
            if (nameTaken)
            {
                return BadRequest(new { message = "A sponsor with that name already exists." });
            }

            var sponsor = new Sponsor
            {
                Name = request.Name,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                LogoUrl = request.LogoUrl,
                TaxNumber = request.TaxNumber
            };
            _db.Sponsors.Add(sponsor);
            await _db.SaveChangesAsync();
            return StatusCode(StatusCodes.Status201Created, ToResponse(sponsor));
        }

        /** <summary>Lists the sponsorship deals attached to an event. Public</summary> */
        [HttpGet("api/events/{eventId:int}/sponsors")]
        [ProducesResponseType(typeof(List<EventSponsorResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetEventSponsors(int eventId)
        {
            bool eventExists = await _db.Events.AnyAsync(e => e.EventId == eventId);
            if (!eventExists)
            {
                return NotFound(new { message = "Event not found." });
            }

            var deals = await _db.EventSponsors
                .Include(es => es.Sponsor)
                .Where(es => es.EventId == eventId)
                .ToListAsync();
            return Ok(deals.Select(ToResponse).ToList());
        }

        /** <summary>Attaches a sponsor to an event owned by the logged-in Organiser</summary> */
        [HttpPost("api/events/{eventId:int}/sponsors")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(EventSponsorResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> AddEventSponsor(int eventId, [FromBody] EventSponsorRequest request)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.EventId == eventId);
            if (ev == null)
            {
                return NotFound(new { message = "Event not found." });
            }

            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (ev.OrganiserId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            var sponsor = await _db.Sponsors.FirstOrDefaultAsync(s => s.SponsorId == request.SponsorId);
            if (sponsor == null)
            {
                return NotFound(new { message = "Sponsor not found." });
            }

            bool alreadyLinked = await _db.EventSponsors.AnyAsync(es => es.EventId == eventId && es.SponsorId == request.SponsorId);
            if (alreadyLinked)
            {
                return Conflict(new { message = "That sponsor is already attached to this event." });
            }

            var deal = new EventSponsor
            {
                EventId = eventId,
                SponsorId = request.SponsorId,
                Amount = request.Amount,
                GearProvided = request.GearProvided,
                Sponsor = sponsor
            };
            _db.EventSponsors.Add(deal);
            await _db.SaveChangesAsync();
            return StatusCode(StatusCodes.Status201Created, ToResponse(deal));
        }

        /** <summary>Removes a sponsor from an event owned by the logged-in Organiser</summary> */
        [HttpDelete("api/events/{eventId:int}/sponsors/{sponsorId:int}")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RemoveEventSponsor(int eventId, int sponsorId)
        {
            var deal = await _db.EventSponsors.Include(es => es.Event)
                .FirstOrDefaultAsync(es => es.EventId == eventId && es.SponsorId == sponsorId);
            if (deal == null)
            {
                return NotFound(new { message = "Sponsorship not found." });
            }

            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (deal.Event.OrganiserId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            _db.EventSponsors.Remove(deal);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        private static SponsorResponse ToResponse(Sponsor s) => new SponsorResponse
        {
            SponsorId = s.SponsorId,
            Name = s.Name,
            Email = s.Email,
            PhoneNumber = s.PhoneNumber,
            LogoUrl = s.LogoUrl,
            TaxNumber = s.TaxNumber
        };

        private static EventSponsorResponse ToResponse(EventSponsor es) => new EventSponsorResponse
        {
            EventSponsorshipId = es.EventSponsorshipId,
            EventId = es.EventId,
            SponsorId = es.SponsorId,
            SponsorName = es.Sponsor.Name,
            Amount = es.Amount,
            GearProvided = es.GearProvided
        };

    }
}
