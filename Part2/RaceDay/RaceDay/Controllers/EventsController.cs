using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Services;
using RaceDay.Auth;
using RaceDay.Data;
using RaceDay.Dtos;
using RaceDay.Models;

namespace RaceDay.Controllers
{
    /* Browsing events (public) and managing them (Organisers). */
    [ApiController]
    [Route("api/events")]
    public class EventsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IImageStore _images;

        public EventsController(AppDbContext db, IImageStore images)
        {
            _db = db;
            _images = images;
        }


        /** <summary>Lists all events. Optional filters: date, event type, location. Public</summary> */
        [HttpGet]
        [ProducesResponseType(typeof(List<EventResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetEvents([FromQuery] DateOnly? date, [FromQuery] int? eventTypeId, [FromQuery] string? location)
        {
            /* Start with all events, plus the related rows ToResponse needs */
            var query = _db.Events
                .Include(e => e.Organiser)
                .Include(e => e.EventType)
                .AsQueryable();

            /* Add each filter only if the caller supplied it */
            if (eventTypeId != null)
            {
                query = query.Where(e => e.EventTypeId == eventTypeId);
            }
            if (!string.IsNullOrWhiteSpace(location))
            {
                query = query.Where(e => e.Location.Contains(location));
            }
            if (date != null)
            {
                query = query.Where(e => DateOnly.FromDateTime(e.EventDate) == date.Value);
            }

            var events = await query.OrderBy(e => e.EventDate).ToListAsync();
            return Ok(events.Select(ToResponse).ToList());
        }

        /** <summary>Returns full detail for one event, including its categories. Public</summary> */
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(EventDetailResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetEvent(int id)
        {
            var ev = await _db.Events
                .Include(e => e.Organiser)
                .Include(e => e.EventType)
                .Include(e => e.Categories)
                .FirstOrDefaultAsync(e => e.EventId == id);

            if (ev == null)
            {
                return NotFound(new { message = "Event not found." });
            }

            var basic = ToResponse(ev);
            var detail = new EventDetailResponse
            {
                EventId = basic.EventId,
                OrganiserId = basic.OrganiserId,
                OrganiserName = basic.OrganiserName,
                EventTypeId = basic.EventTypeId,
                EventTypeName = basic.EventTypeName,
                Name = basic.Name,
                Description = basic.Description,
                EventDate = basic.EventDate,
                Location = basic.Location,
                DistanceKm = basic.DistanceKm,
                BannerImageUrl = basic.BannerImageUrl,
                Categories = ev.Categories.Select(c => new CategoryResponse
                {
                    CategoryId = c.CategoryId,
                    EventId = c.EventId,
                    Name = c.Name,
                    MinAge = c.MinAge,
                    MaxAge = c.MaxAge,
                    DistanceKm = c.DistanceKm
                }).ToList()
            };
            return Ok(detail);
        }

        /** <summary>Creates a new event owned by the logged-in Organiser</summary> */
        [HttpPost]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(EventResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> CreateEvent([FromBody] EventRequest request)
        {
            /* The chosen event type must exist */
            bool typeExists = await _db.EventTypes.AnyAsync(t => t.EventTypeId == request.EventTypeId);
            if (!typeExists)
            {
                return BadRequest(new { message = "That event type does not exist." });
            }

            /* The filter guarantees a logged-in user, so this is safe */
            int organiserId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;

            var ev = new Event
            {
                OrganiserId = organiserId,
                EventTypeId = request.EventTypeId,
                Name = request.Name,
                Description = request.Description,
                EventDate = request.EventDate,
                Location = request.Location,
                DistanceKm = request.DistanceKm
            };


            _db.Events.Add(ev);
            await _db.SaveChangesAsync();

            /* Reload with the related rows so ToResponse can read OrganiserName and EventTypeName */
            await _db.Entry(ev).Reference(e => e.Organiser).LoadAsync();
            await _db.Entry(ev).Reference(e => e.EventType).LoadAsync();

            return StatusCode(StatusCodes.Status201Created, ToResponse(ev));
        }

        /* Converts a database Event row into the EventResponse the client sees */
        private static EventResponse ToResponse(Event e) => new EventResponse
        {
            EventId = e.EventId,
            OrganiserId = e.OrganiserId,
            OrganiserName = e.Organiser.FullName,
            EventTypeId = e.EventTypeId,
            EventTypeName = e.EventType.TypeName,
            Name = e.Name,
            Description = e.Description,
            EventDate = e.EventDate,
            Location = e.Location,
            DistanceKm = e.DistanceKm,
            BannerImageUrl = e.BannerImageUrl
        };


        /** <summary>Updates an event owned by the logged-in Organiser</summary> */
        [HttpPut("{id:int}")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateEvent(int id, [FromBody] EventRequest request)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.EventId == id);
            if (ev == null)
            {
                return NotFound(new { message = "Event not found." });
            }

            /* Only the Organiser who created the event may change it */
            int currentUserId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (ev.OrganiserId != currentUserId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            bool typeExists = await _db.EventTypes.AnyAsync(t => t.EventTypeId == request.EventTypeId);
            if (!typeExists)
            {
                return BadRequest(new { message = "That event type does not exist." });
            }

            ev.EventTypeId = request.EventTypeId;
            ev.Name = request.Name;
            ev.Description = request.Description;
            ev.EventDate = request.EventDate;
            ev.Location = request.Location;
            ev.DistanceKm = request.DistanceKm;
            await _db.SaveChangesAsync();

            await _db.Entry(ev).Reference(e => e.Organiser).LoadAsync();
            await _db.Entry(ev).Reference(e => e.EventType).LoadAsync();
            return Ok(ToResponse(ev));
        }
        /** <summary>Deletes an event owned by the logged-in Organiser</summary> */
        [HttpDelete("{id:int}")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.EventId == id);
            if (ev == null)
            {
                return NotFound(new { message = "Event not found." });
            }

            int currentUserId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (ev.OrganiserId != currentUserId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            /* The database blocks deleting an event that still has child rows (Restrict),
               so check first and give a clear message instead of a 500 error. */
            bool hasChildren =
                await _db.Categories.AnyAsync(c => c.EventId == id) ||
                await _db.Enrolments.AnyAsync(en => en.EventId == id) ||
                await _db.EventSponsors.AnyAsync(s => s.EventId == id);
            if (hasChildren)
            {
                return Conflict(new { message = "Remove the event's categories, enrolments and sponsors first." });
            }

            _db.Events.Remove(ev);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        /** <summary>Uploads or replaces the event banner image (Azure Blob Storage is added in Part 3)</summary> */
        [HttpPost("{id:int}/banner")]
        [Consumes("multipart/form-data")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(ImageUrlResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UploadBanner(int id, IFormFile file)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.EventId == id);
            if (ev == null)
            {
                return NotFound(new { message = "Event not found." });
            }

            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (ev.OrganiserId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            var (url, error) = await _images.SaveAsync(file, "banners");
            if (error != null)
            {
                return BadRequest(new { message = error });
            }

            ev.BannerImageUrl = url;
            await _db.SaveChangesAsync();
            return Ok(new ImageUrlResponse { Url = url! });
        }



    }
}
