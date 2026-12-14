using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Data;
using RaceDay.Dtos;

namespace RaceDay.Controllers
{
    /* The lookup list of event types (Run, Walk, Cycle). */
    [ApiController]
    [Route("api/event-types")]
    public class EventTypesController : ControllerBase
    {
        private readonly AppDbContext _db;

        public EventTypesController(AppDbContext db)
        {
            _db = db;
        }

        /** <summary>Lists the available event types, for form dropdowns. Public</summary> */
        [HttpGet]
        [ProducesResponseType(typeof(List<EventTypeResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetEventTypes()
        {
            var types = await _db.EventTypes
                .OrderBy(t => t.EventTypeId)
                .Select(t => new EventTypeResponse { EventTypeId = t.EventTypeId, TypeName = t.TypeName })
                .ToListAsync();
            return Ok(types);
        }
    }
}
