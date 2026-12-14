using Microsoft.AspNetCore.Mvc;
using RaceDay.Auth;
using RaceDay.Data;
using RaceDay.Dtos;
using Microsoft.EntityFrameworkCore;
using RaceDay.Models;


namespace RaceDay.Controllers
{
    /* Age or distance categories within an event. */
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly AppDbContext _db;

        public CategoriesController(AppDbContext db)
        {
            _db = db;
        }

        /** <summary>Lists all categories for a given event. Public</summary> */
        [HttpGet("api/events/{eventId:int}/categories")]
        [ProducesResponseType(typeof(List<CategoryResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetCategories(int eventId)
        {
            bool eventExists = await _db.Events.AnyAsync(e => e.EventId == eventId);
            if (!eventExists)
            {
                return NotFound(new { message = "Event not found." });
            }

            var categories = await _db.Categories
                .Where(c => c.EventId == eventId)
                .OrderBy(c => c.Name)
                .Select(c => ToResponse(c))
                .ToListAsync();
            return Ok(categories);
        }

        /** <summary>Adds a category to an event owned by the logged-in Organiser</summary> */
        [HttpPost("api/events/{eventId:int}/categories")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CreateCategory(int eventId, [FromBody] CategoryRequest request)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.EventId == eventId);
            if (ev == null)
            {
                return NotFound(new { message = "Event not found." });
            }

            /* Only the event's own Organiser may add categories */
            int currentUserId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (ev.OrganiserId != currentUserId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            /* The database requires MinAge <= MaxAge, so reject bad input with a clear message */
            if (request.MinAge != null && request.MaxAge != null && request.MinAge > request.MaxAge)
            {
                return BadRequest(new { message = "MinAge cannot be greater than MaxAge." });
            }

            /* Names are unique within one event */
            bool nameTaken = await _db.Categories.AnyAsync(c => c.EventId == eventId && c.Name == request.Name);
            if (nameTaken)
            {
                return Conflict(new { message = "This event already has a category with that name." });
            }

            var category = new Category
            {
                EventId = eventId,
                Name = request.Name,
                MinAge = request.MinAge,
                MaxAge = request.MaxAge,
                DistanceKm = request.DistanceKm
            };
            _db.Categories.Add(category);
            await _db.SaveChangesAsync();
            return StatusCode(StatusCodes.Status201Created, ToResponse(category));
        }

        /** <summary>Updates a category on an event owned by the logged-in Organiser</summary> */
        [HttpPut("api/categories/{id:int}")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] CategoryRequest request)
        {
            var category = await _db.Categories.Include(c => c.Event).FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null)
            {
                return NotFound(new { message = "Category not found." });
            }

            int currentUserId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (category.Event.OrganiserId != currentUserId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            if (request.MinAge != null && request.MaxAge != null && request.MinAge > request.MaxAge)
            {
                return BadRequest(new { message = "MinAge cannot be greater than MaxAge." });
            }

            bool nameTaken = await _db.Categories.AnyAsync(c => c.EventId == category.EventId && c.Name == request.Name && c.CategoryId != id);
            if (nameTaken)
            {
                return Conflict(new { message = "This event already has a category with that name." });
            }

            category.Name = request.Name;
            category.MinAge = request.MinAge;
            category.MaxAge = request.MaxAge;
            category.DistanceKm = request.DistanceKm;
            await _db.SaveChangesAsync();
            return Ok(ToResponse(category));
        }

        /** <summary>Removes a category. Refused with 409 if it has active enrolments</summary> */
        [HttpDelete("api/categories/{id:int}")]
        [SessionAuthorize(Roles.Organiser)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _db.Categories.Include(c => c.Event).FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null)
            {
                return NotFound(new { message = "Category not found." });
            }

            int currentUserId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            if (category.Event.OrganiserId != currentUserId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            /* Enrolments point at categories (Restrict), so refuse if anyone has enrolled */
            bool inUse = await _db.Enrolments.AnyAsync(e => e.CategoryId == id);
            if (inUse)
            {
                return Conflict(new { message = "Participants are enrolled in this category." });
            }

            _db.Categories.Remove(category);
            await _db.SaveChangesAsync();
            return NoContent();
        }
        private static CategoryResponse ToResponse(Category c) => new CategoryResponse
        {
            CategoryId = c.CategoryId,
            EventId = c.EventId,
            Name = c.Name,
            MinAge = c.MinAge,
            MaxAge = c.MaxAge,
            DistanceKm = c.DistanceKm
        };

    }
}
