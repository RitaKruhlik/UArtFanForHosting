// CONTROLLER - organizer event and venue management
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.ViewModels;

namespace UArtFan.Controllers
{
    public class OrganizerController : Controller
    {
        private const string UserIdSessionKey = "UserID";
        private const string RoleNameSessionKey = "RoleName";

        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public OrganizerController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            var roleName = HttpContext.Session.GetString(RoleNameSessionKey);

            if (!userId.HasValue)
            {
                context.Result = RedirectToAction("Login", "Account");
                return;
            }

            if (roleName != "Organizer" && roleName != "Administrator")
            {
                TempData["ErrorMessage"] = "Organizer access is required.";
                context.Result = RedirectToAction("Index", "Home");
                return;
            }

            base.OnActionExecuting(context);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var eventsQuery = ScopedEvents(scope);
            var ticketsQuery = eventsQuery.SelectMany(e => e.Tickets);

            var model = new OrganizerDashboardViewModel
            {
                OrganizationName = scope.OrganizationName,
                PositionTitle = scope.PositionTitle,
                TotalEvents = await eventsQuery.CountAsync(),
                TotalVenues = await ScopedVenues(scope).CountAsync(),
                TotalTicketReservations = await ticketsQuery.CountAsync(),
                ReservedTicketValue = await ticketsQuery.Where(t => t.Status == "Reserved").SumAsync(t => (decimal?)t.Price) ?? 0m,
                RecentEvents = await eventsQuery
                    .Include(e => e.Venue)
                    .OrderByDescending(e => e.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentReservations = await ticketsQuery
                    .Include(t => t.User)
                    .Include(t => t.Event)
                        .ThenInclude(e => e!.Venue)
                    .OrderByDescending(t => t.ReservationDate)
                    .Take(5)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Events()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var events = await ScopedEvents(scope)
                .Include(e => e.Venue)
                .OrderBy(e => e.StartDate)
                .ToListAsync();

            return View(events);
        }

        [HttpGet]
        public async Task<IActionResult> CreateEvent()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            await PopulateVenueDropdown(scope);
            await PopulateTagList();
            return View(new OrganizerEventFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEvent(OrganizerEventFormViewModel model)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            if (!await CanUseVenue(scope, model.VenueID))
            {
                ModelState.AddModelError(nameof(model.VenueID), "Choose a venue from your organization.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateVenueDropdown(scope);
                await PopulateTagList(model.TagIDs);
                return View(model);
            }

            var imagePath = await SaveEventImage(model) ?? model.ImageUrl;
            var organizerId = scope.IsAdmin
                ? await _context.Organizers.Where(o => o.OrganizationID == scope.OrganizationID).Select(o => o.OrganizerID).FirstOrDefaultAsync()
                : scope.OrganizerID;

            if (organizerId == 0)
            {
                ModelState.AddModelError("", "No organizer profile is connected to this organization.");
                await PopulateVenueDropdown(scope);
                return View(model);
            }

            var newEvent = new Event
            {
                OrganizerID = organizerId,
                VenueID = model.VenueID,
                Title = model.Title.Trim(),
                City = model.City.Trim(),
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                Price = model.Price,
                Description = model.Description,
                ImageUrl = imagePath
            };

            _context.Events.Add(newEvent);
            await _context.SaveChangesAsync();
            await UpdateEventTags(newEvent.EventID, model.TagIDs);
            TempData["SuccessMessage"] = "Exhibition created.";
            return RedirectToAction(nameof(Events));
        }

        [HttpGet]
        public async Task<IActionResult> EditEvent(int id)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var eventItem = await ScopedEvents(scope).Include(e => e.Venue).SingleOrDefaultAsync(e => e.EventID == id);
            if (eventItem == null) return NotFound();

            await PopulateVenueDropdown(scope);
            await PopulateTagList((await _context.EventTags.Where(et => et.EventID == id).Select(et => et.TagID).ToListAsync()));
            return View(new OrganizerEventFormViewModel
            {
                EventID = eventItem.EventID,
                Title = eventItem.Title,
                VenueID = eventItem.VenueID,
                City = eventItem.City,
                StartDate = eventItem.StartDate,
                EndDate = eventItem.EndDate,
                Price = eventItem.Price,
                Description = eventItem.Description,
                ImageUrl = eventItem.ImageUrl
                , TagIDs = eventItem.EventTags?.Select(et => et.TagID).ToList() ?? new List<int>()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditEvent(int id, OrganizerEventFormViewModel model)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var eventItem = await ScopedEvents(scope).SingleOrDefaultAsync(e => e.EventID == id);
            if (eventItem == null) return NotFound();

            if (!await CanUseVenue(scope, model.VenueID))
            {
                ModelState.AddModelError(nameof(model.VenueID), "Choose a venue from your organization.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateVenueDropdown(scope);
                await PopulateTagList(model.TagIDs);
                return View(model);
            }

            eventItem.Title = model.Title.Trim();
            eventItem.VenueID = model.VenueID;
            eventItem.City = model.City.Trim();
            eventItem.StartDate = model.StartDate;
            eventItem.EndDate = model.EndDate;
            eventItem.Price = model.Price;
            eventItem.Description = model.Description;
            eventItem.ImageUrl = await SaveEventImage(model) ?? model.ImageUrl;

            await _context.SaveChangesAsync();
            await UpdateEventTags(eventItem.EventID, model.TagIDs);
            TempData["SuccessMessage"] = "Exhibition updated.";
            return RedirectToAction(nameof(Events));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var eventItem = await ScopedEvents(scope).SingleOrDefaultAsync(e => e.EventID == id);
            if (eventItem == null) return NotFound();

            var hasTickets = await _context.Tickets.AnyAsync(t => t.EventID == id);
            if (hasTickets)
            {
                TempData["ErrorMessage"] = "This exhibition has ticket reservations and cannot be deleted.";
                return RedirectToAction(nameof(Events));
            }

            await RemoveEventDependencies(eventItem.EventID);
            _context.Events.Remove(eventItem);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Exhibition deleted.";
            return RedirectToAction(nameof(Events));
        }

        [HttpGet]
        public async Task<IActionResult> Venues()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var venues = await ScopedVenues(scope)
                .OrderBy(v => v.City)
                .ThenBy(v => v.Name)
                .ToListAsync();

            return View(venues);
        }

        [HttpGet]
        public IActionResult CreateVenue()
        {
            return View(new OrganizerVenueFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVenue(OrganizerVenueFormViewModel model)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _context.Venues.Add(new Venue
            {
                OrganizationID = scope.OrganizationID,
                Name = model.Name.Trim(),
                City = model.City.Trim(),
                Address = model.Address.Trim(),
                Latitude = model.Latitude,
                Longitude = model.Longitude,
                Description = model.Description,
                ImageUrl = await SaveUpload(model.ImageFile, "venues") ?? model.ImageUrl
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Venue created.";
            return RedirectToAction(nameof(Venues));
        }

        [HttpGet]
        public async Task<IActionResult> EditVenue(int id)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var venue = await ScopedVenues(scope).SingleOrDefaultAsync(v => v.VenueID == id);
            if (venue == null) return NotFound();

            return View(new OrganizerVenueFormViewModel
            {
                VenueID = venue.VenueID,
                Name = venue.Name,
                City = venue.City,
                Address = venue.Address,
                Latitude = venue.Latitude,
                Longitude = venue.Longitude,
                Description = venue.Description,
                ImageUrl = venue.ImageUrl
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVenue(int id, OrganizerVenueFormViewModel model)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var venue = await ScopedVenues(scope).SingleOrDefaultAsync(v => v.VenueID == id);
            if (venue == null) return NotFound();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            venue.Name = model.Name.Trim();
            venue.City = model.City.Trim();
            venue.Address = model.Address.Trim();
            venue.Latitude = model.Latitude;
            venue.Longitude = model.Longitude;
            venue.Description = model.Description;
            venue.ImageUrl = await SaveUpload(model.ImageFile, "venues") ?? model.ImageUrl;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Venue updated.";
            return RedirectToAction(nameof(Venues));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVenue(int id)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var venue = await ScopedVenues(scope).Include(v => v.Events).SingleOrDefaultAsync(v => v.VenueID == id);
            if (venue == null) return NotFound();

            if (venue.Events.Any())
            {
                TempData["SuccessMessage"] = "Venue has exhibitions and cannot be deleted yet.";
                return RedirectToAction(nameof(Venues));
            }

            _context.Venues.Remove(venue);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Venue deleted.";
            return RedirectToAction(nameof(Venues));
        }

        [HttpGet]
        public async Task<IActionResult> Analytics()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var rows = await ScopedEvents(scope)
                .Include(e => e.Venue)
                .Include(e => e.Tickets)
                .Select(e => new OrganizerReportRowViewModel
                {
                    EventTitle = e.Title,
                    Venue = e.Venue != null ? e.Venue.Name : "",
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    ReservedCount = e.Tickets.Count(t => t.Status == "Reserved"),
                    UsedCount = e.Tickets.Count(t => t.Status == "Used"),
                    CancelledCount = e.Tickets.Count(t => t.Status == "Cancelled"),
                    ExpiredCount = e.Tickets.Count(t => t.Status == "Expired"),
                    ViewsCount = _context.EventViews.Count(v => v.EventID == e.EventID),
                    ReservedTicketValue = e.Tickets.Where(t => t.Status == "Reserved").Sum(t => t.Price)
                })
                .OrderByDescending(r => r.ViewsCount)
                .ThenByDescending(r => r.ReservedCount)
                .ToListAsync();

            var model = new OrganizerAnalyticsViewModel
            {
                TotalEvents = rows.Count,
                TotalReservations = rows.Sum(row => row.ReservedCount + row.UsedCount + row.CancelledCount + row.ExpiredCount),
                TotalViews = rows.Sum(row => row.ViewsCount),
                TotalReserved = rows.Sum(row => row.ReservedCount),
                TotalCancelled = rows.Sum(row => row.CancelledCount),
                ReservedTicketValue = rows.Sum(row => row.ReservedTicketValue),
                TopEventTitle = rows
                    .OrderByDescending(row => row.ViewsCount)
                    .ThenByDescending(row => row.ReservedCount + row.UsedCount)
                    .Select(row => row.EventTitle)
                    .FirstOrDefault() ?? "No exhibitions yet",
                Rows = rows
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Reports()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Organizer profile is required.");

            var eventIds = await ScopedEvents(scope).Select(e => e.EventID).ToListAsync();
            var model = new OrganizerReportsViewModel
            {
                Reports = await _context.ContentReports
                    .Include(r => r.ReporterUser)
                    .Include(r => r.Event)
                        .ThenInclude(e => e!.Venue)
                    .Where(r => r.EventID.HasValue && eventIds.Contains(r.EventID.Value))
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync()
            };

            return View(model);
        }

        private IQueryable<Event> ScopedEvents(OrganizerScope scope)
        {
            var query = _context.Events.AsQueryable();
            return scope.IsAdmin
                ? query
                : query.Where(e => e.Venue != null && e.Venue.OrganizationID == scope.OrganizationID);
        }

        private IQueryable<Venue> ScopedVenues(OrganizerScope scope)
        {
            var query = _context.Venues.AsQueryable();
            return scope.IsAdmin ? query : query.Where(v => v.OrganizationID == scope.OrganizationID);
        }

        private async Task<bool> CanUseVenue(OrganizerScope scope, int venueId)
        {
            return await ScopedVenues(scope).AnyAsync(v => v.VenueID == venueId);
        }

        private async Task PopulateVenueDropdown(OrganizerScope scope)
        {
            var venues = await ScopedVenues(scope)
                .OrderBy(v => v.Name)
                .ToListAsync();

            ViewBag.Venues = new SelectList(venues, "VenueID", "Name");
        }

        private async Task<OrganizerScope?> GetScopeAsync()
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            var roleName = HttpContext.Session.GetString(RoleNameSessionKey);
            if (!userId.HasValue) return null;

            if (roleName == "Administrator")
            {
                var firstOrganization = await _context.Organizations.OrderBy(o => o.Name).FirstOrDefaultAsync();
                if (firstOrganization == null) return null;

                return new OrganizerScope(true, 0, firstOrganization.OrganizationID, firstOrganization.Name, "Administrator");
            }

            var organizer = await _context.Organizers
                .Include(o => o.Organization)
                .SingleOrDefaultAsync(o => o.UserID == userId.Value);

            if (organizer?.Organization == null) return null;

            return new OrganizerScope(false, organizer.OrganizerID, organizer.OrganizationID, organizer.Organization.Name, organizer.PositionTitle);
        }

        private async Task<string?> SaveUpload(IFormFile? file, string folder)
        {
            if (file == null || file.Length == 0) return null;

            var extension = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{extension}";
            var relativeFolder = Path.Combine("images", folder);
            var absoluteFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
            Directory.CreateDirectory(absoluteFolder);

            var absolutePath = Path.Combine(absoluteFolder, fileName);
            await using var stream = System.IO.File.Create(absolutePath);
            await file.CopyToAsync(stream);

            return "/" + relativeFolder.Replace("\\", "/") + "/" + fileName;
        }

        private async Task<string?> SaveEventImage(OrganizerEventFormViewModel model)
        {
            if (!string.IsNullOrWhiteSpace(model.CroppedImageData))
            {
                var commaIndex = model.CroppedImageData.IndexOf(',');
                var base64 = commaIndex >= 0 ? model.CroppedImageData[(commaIndex + 1)..] : model.CroppedImageData;
                var bytes = Convert.FromBase64String(base64);
                var relativeFolder = Path.Combine("images", "events");
                var absoluteFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
                Directory.CreateDirectory(absoluteFolder);

                var fileName = $"{Guid.NewGuid()}.png";
                var absolutePath = Path.Combine(absoluteFolder, fileName);
                await System.IO.File.WriteAllBytesAsync(absolutePath, bytes);

                return "/" + relativeFolder.Replace("\\", "/") + "/" + fileName;
            }

            return await SaveUpload(model.ImageFile, "events");
        }

        private async Task PopulateTagList(IEnumerable<int>? selected = null)
        {
            var tags = await _context.Tags.OrderBy(t => t.TagName).ToListAsync();
            ViewBag.Tags = new MultiSelectList(tags, "TagID", "TagName", selected);
        }

        private async Task UpdateEventTags(int eventId, IEnumerable<int>? tagIds)
        {
            tagIds ??= Array.Empty<int>();

            var existing = await _context.EventTags.Where(et => et.EventID == eventId).ToListAsync();
            _context.EventTags.RemoveRange(existing);

            var distinctIds = tagIds.Distinct();
            foreach (var tagId in distinctIds)
            {
                // ensure tag exists
                var tagExists = await _context.Tags.AnyAsync(t => t.TagID == tagId);
                if (tagExists)
                {
                    _context.EventTags.Add(new EventTag { EventID = eventId, TagID = tagId });
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task RemoveEventDependencies(int eventId)
        {
            var eventTags = await _context.EventTags.Where(et => et.EventID == eventId).ToListAsync();
            var eventReports = await _context.ContentReports.Where(cr => cr.EventID == eventId).ToListAsync();
            var eventViews = await _context.EventViews.Where(ev => ev.EventID == eventId).ToListAsync();
            var hiddenEvents = await _context.UserHiddenEvents.Where(he => he.EventID == eventId).ToListAsync();
            var linkedArticles = await _context.Articles.Where(a => a.EventID == eventId).ToListAsync();

            foreach (var article in linkedArticles)
            {
                article.EventID = null;
            }

            _context.EventTags.RemoveRange(eventTags);
            _context.ContentReports.RemoveRange(eventReports);
            _context.EventViews.RemoveRange(eventViews);
            _context.UserHiddenEvents.RemoveRange(hiddenEvents);
        }

        private IActionResult AccessDenied(string message)
        {
            TempData["ErrorMessage"] = message;
            return RedirectToAction("Index", "Home");
        }

        private record OrganizerScope(bool IsAdmin, int OrganizerID, int OrganizationID, string OrganizationName, string? PositionTitle);
    }
}
