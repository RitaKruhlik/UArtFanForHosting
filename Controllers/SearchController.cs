// CONTROLLER - search page and query handling
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UArtFan.Data;
using UArtFan.ViewModels;

namespace UArtFan.Controllers
{
    public class SearchController : Controller
    {
        private readonly AppDbContext _context;

        public SearchController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? query)
        {
            var searchTerm = (query ?? "").Trim();
            var model = new SearchResultsViewModel { Query = searchTerm };

            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return View(model);
            }

            var normalized = searchTerm.ToLower();
            var selectedCity = HttpContext.Session.GetString("SelectedCity") ?? "All cities";
            var shouldFilterCity = !selectedCity.Equals("All cities", StringComparison.OrdinalIgnoreCase);

            var eventQuery = _context.Events
                .Include(e => e.Venue)
                .Where(e =>
                    e.Title.ToLower().Contains(normalized) ||
                    e.City.ToLower().Contains(normalized) ||
                    (e.Description != null && e.Description.ToLower().Contains(normalized)) ||
                    (e.Venue != null && e.Venue.Name.ToLower().Contains(normalized)));

            if (shouldFilterCity)
            {
                eventQuery = eventQuery.Where(e => e.City == selectedCity || (e.Venue != null && e.Venue.City == selectedCity));
            }

            model.Events = await eventQuery
                .OrderBy(e => e.StartDate)
                .Take(12)
                .ToListAsync();

            model.Articles = await _context.Articles
                .Include(a => a.Writer)
                .Where(a =>
                    a.Title.ToLower().Contains(normalized) ||
                    a.ArticleText.ToLower().Contains(normalized) ||
                    (a.Writer != null && a.Writer.PenName.ToLower().Contains(normalized)))
                .OrderByDescending(a => a.PublishedAt)
                .Take(8)
                .ToListAsync();

            var venueQuery = _context.Venues
                .Include(v => v.Organization)
                .Where(v =>
                    v.Name.ToLower().Contains(normalized) ||
                    v.City.ToLower().Contains(normalized) ||
                    v.Address.ToLower().Contains(normalized) ||
                    (v.Description != null && v.Description.ToLower().Contains(normalized)) ||
                    (v.Organization != null && v.Organization.Name.ToLower().Contains(normalized)));

            if (shouldFilterCity)
            {
                venueQuery = venueQuery.Where(v => v.City == selectedCity);
            }

            model.Venues = await venueQuery
                .OrderBy(v => v.Name)
                .Take(8)
                .ToListAsync();

            model.Organizations = await _context.Organizations
                .Where(o =>
                    o.Name.ToLower().Contains(normalized) ||
                    o.Type.ToLower().Contains(normalized) ||
                    (o.Description != null && o.Description.ToLower().Contains(normalized)))
                .OrderBy(o => o.Name)
                .Take(8)
                .ToListAsync();

            return View(model);
        }
    }
}
