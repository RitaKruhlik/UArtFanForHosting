// CONTROLLER - exhibition details and event actions
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.Services;

namespace UArtFan.Controllers
{
    public class EventsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly RecommendationService _recommendations;

        public EventsController(AppDbContext context, RecommendationService recommendations)
        {
            _context = context;
            _recommendations = recommendations;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var selectedEvent = await _context.Events
                .Include(e => e.Venue)
                .Include(e => e.Organizer)
                    .ThenInclude(o => o!.Organization)
                .Include(e => e.EventTags)
                    .ThenInclude(et => et.Tag)
                .SingleOrDefaultAsync(e => e.EventID == id);

            if (selectedEvent == null)
            {
                return NotFound();
            }

            var userId = HttpContext.Session.GetInt32("UserID");
            if (userId.HasValue)
            {
                await _recommendations.TrackEventView(userId.Value, id);
                await _context.SaveChangesAsync();
            }

            return View(selectedEvent);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Report(int eventId, string category, string reason)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var exists = await _context.Events.AnyAsync(e => e.EventID == eventId);
            if (!exists)
            {
                return NotFound();
            }

            _context.ContentReports.Add(new ContentReport
            {
                ReporterUserID = userId.Value,
                EventID = eventId,
                ContentType = "Event",
                Category = string.IsNullOrWhiteSpace(category) ? "Other" : category.Trim(),
                Reason = string.IsNullOrWhiteSpace(reason) ? "No details provided." : reason.Trim(),
                Status = "Open",
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Report submitted.";
            return RedirectToAction(nameof(Details), new { id = eventId });
        }
    }
}
