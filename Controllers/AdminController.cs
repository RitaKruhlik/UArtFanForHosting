// CONTROLLER - admin dashboard and data management tools
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using UArtFan.Data;
using UArtFan.Helpers;
using UArtFan.Models;
using UArtFan.ViewModels;

namespace UArtFan.Controllers
{
    public class AdminController : Controller
    {
        private const string UserIdSessionKey = "UserID";
        private const string RoleNameSessionKey = "RoleName";

        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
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

            if (roleName != "Administrator")
            {
                TempData["ErrorMessage"] = "Administrator access is required.";
                context.Result = RedirectToAction("Index", "Home");
                return;
            }

            base.OnActionExecuting(context);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new AdminDashboardViewModel
            {
                TotalUsers = await _context.Users.CountAsync(),
                TotalWriters = await _context.Writers.CountAsync(),
                TotalOrganizers = await _context.Organizers.CountAsync(),
                TotalOrganizations = await _context.Organizations.CountAsync(),
                TotalVenues = await _context.Venues.CountAsync(),
                TotalEvents = await _context.Events.CountAsync(),
                TotalArticles = await _context.Articles.CountAsync(),
                TotalTicketReservations = await _context.Tickets.CountAsync(),
                TotalReservedTickets = await _context.Tickets.CountAsync(t => t.Status == "Reserved"),
                TotalCancelledTickets = await _context.Tickets.CountAsync(t => t.Status == "Cancelled"),
                ReservedTicketValue = await _context.Tickets
                    .Where(t => t.Status == "Reserved")
                    .SumAsync(t => (decimal?)t.Price) ?? 0m
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            ViewBag.Roles = await _context.Roles.OrderBy(r => r.RoleName).ToListAsync();
            ViewBag.CurrentUserID = HttpContext.Session.GetInt32(UserIdSessionKey);

            var users = await _context.Users
                .Include(u => u.Role)
                .OrderBy(u => u.Username)
                .ToListAsync();

            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeUserRole(int userId, int roleId)
        {
            var currentUserId = HttpContext.Session.GetInt32(UserIdSessionKey);
            var user = await _context.Users.Include(u => u.Role).SingleOrDefaultAsync(u => u.UserID == userId);
            var role = await _context.Roles.SingleOrDefaultAsync(r => r.RoleID == roleId);

            if (user == null || role == null)
            {
                return NotFound();
            }

            if (currentUserId == userId && user.Role?.RoleName == "Administrator" && role.RoleName != "Administrator")
            {
                TempData["SuccessMessage"] = "You cannot remove your own administrator role.";
                return RedirectToAction(nameof(Users));
            }

            user.RoleID = role.RoleID;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "User role updated.";
            return RedirectToAction(nameof(Users));
        }

        [HttpGet]
        public async Task<IActionResult> Events()
        {
            var events = await _context.Events
                .Include(e => e.Venue)
                .Include(e => e.Organizer)
                    .ThenInclude(o => o!.User)
                .Include(e => e.Organizer)
                    .ThenInclude(o => o!.Organization)
                .OrderBy(e => e.StartDate)
                .ToListAsync();

            return View(events);
        }

        [HttpGet]
        public async Task<IActionResult> Articles()
        {
            var articles = await _context.Articles
                .Include(a => a.Writer)
                    .ThenInclude(w => w!.User)
                .Include(a => a.ArticleLikes)
                .Include(a => a.ArticleComments)
                .OrderByDescending(a => a.PublishedAt)
                .ToListAsync();

            return View(articles);
        }

        [HttpGet]
        public async Task<IActionResult> Tickets()
        {
            var tickets = await _context.Tickets
                .Include(t => t.User)
                .Include(t => t.Event)
                    .ThenInclude(e => e!.Venue)
                .OrderByDescending(t => t.ReservationDate)
                .ToListAsync();

            return View(tickets);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeTicketStatus(int ticketId, string status)
        {
            var allowedStatuses = new[] { "Reserved", "Used", "Cancelled", "Expired" };
            var ticket = await _context.Tickets.SingleOrDefaultAsync(t => t.TicketID == ticketId);

            if (ticket == null)
            {
                return NotFound();
            }

            if (!allowedStatuses.Contains(status))
            {
                TempData["SuccessMessage"] = "Invalid ticket status.";
                return RedirectToAction(nameof(Tickets));
            }

            ticket.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Ticket status updated.";
            return RedirectToAction(nameof(Tickets));
        }

        [HttpGet]
        public async Task<IActionResult> Organizations()
        {
            var organizations = await _context.Organizations
                .Include(o => o.Organizers)
                .Include(o => o.Venues)
                .OrderBy(o => o.Name)
                .ToListAsync();

            return View(organizations);
        }

        [HttpGet]
        public IActionResult CreateOrganization()
        {
            return View(new CreateOrganizationViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrganization(CreateOrganizationViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _context.Organizations.Add(new Organization
            {
                Name = model.Name.Trim(),
                Type = model.Type.Trim(),
                Description = model.Description,
                Email = model.Email,
                Phone = model.Phone,
                Website = model.Website
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Organization created.";

            return RedirectToAction(nameof(Organizations));
        }

        [HttpGet]
        public async Task<IActionResult> Venues()
        {
            var venues = await _context.Venues
                .Include(v => v.Organization)
                .OrderBy(v => v.City)
                .ThenBy(v => v.Name)
                .ToListAsync();

            return View(venues);
        }

        [HttpGet]
        public async Task<IActionResult> Analytics()
        {
            var organizations = await _context.Organizations
                .Include(o => o.Venues)
                    .ThenInclude(v => v.Events)
                        .ThenInclude(e => e.Tickets)
                .ToListAsync();

            var venues = await _context.Venues
                .Include(v => v.Organization)
                .Include(v => v.Events)
                    .ThenInclude(e => e.Tickets)
                .ToListAsync();

            var model = new AdminAnalyticsViewModel
            {
                ArticleReports = await _context.Articles
                    .Include(a => a.Writer)
                    .Include(a => a.ArticleLikes)
                    .Include(a => a.ArticleComments)
                    .Select(a => new ArticleReportRowViewModel
                    {
                        Title = a.Title,
                        Writer = a.Writer != null ? a.Writer.PenName : "",
                        ViewsCount = _context.ArticleViews.Count(v => v.ArticleID == a.ArticleID),
                        LikesCount = a.ArticleLikes.Count,
                        CommentsCount = a.ArticleComments.Count
                    })
                    .OrderByDescending(a => a.ViewsCount)
                    .ThenByDescending(a => a.LikesCount)
                    .ThenByDescending(a => a.CommentsCount)
                    .Take(10)
                    .ToListAsync(),

                EventReports = await _context.Events
                    .Include(e => e.Organizer)
                        .ThenInclude(o => o!.Organization)
                    .Include(e => e.Venue)
                    .Include(e => e.Tickets)
                    .Select(e => new EventReportRowViewModel
                    {
                        Title = e.Title,
                        Organization = e.Organizer != null && e.Organizer.Organization != null ? e.Organizer.Organization.Name : "",
                        Venue = e.Venue != null ? e.Venue.Name : "",
                        ViewsCount = _context.EventViews.Count(v => v.EventID == e.EventID),
                        ReservedTickets = e.Tickets.Count(t => t.Status == "Reserved"),
                        ReservedTicketValue = e.Tickets.Where(t => t.Status == "Reserved").Sum(t => t.Price)
                    })
                    .OrderByDescending(e => e.ViewsCount)
                    .ThenByDescending(e => e.ReservedTickets)
                    .ThenByDescending(e => e.ReservedTicketValue)
                    .Take(10)
                    .ToListAsync(),

                OrganizationReports = organizations
                    .Select(o =>
                    {
                        var events = o.Venues.SelectMany(v => v.Events).ToList();
                        var tickets = events.SelectMany(e => e.Tickets).Where(t => t.Status == "Reserved").ToList();

                        return new OrganizationReportRowViewModel
                        {
                            Organization = o.Name,
                            VenuesCount = o.Venues.Count,
                            EventsCount = events.Count,
                            EventViewsCount = events.Sum(e => _context.EventViews.Count(v => v.EventID == e.EventID)),
                            ReservedTickets = tickets.Count,
                            ReservedTicketValue = tickets.Sum(t => t.Price)
                        };
                    })
                    .OrderByDescending(o => o.EventViewsCount)
                    .ThenByDescending(o => o.ReservedTickets)
                    .ThenByDescending(o => o.ReservedTicketValue)
                    .ToList(),

                VenueReports = venues
                    .Select(v =>
                    {
                        var tickets = v.Events.SelectMany(e => e.Tickets).Where(t => t.Status == "Reserved").ToList();

                        return new VenueReportRowViewModel
                        {
                            Venue = v.Name,
                            Organization = v.Organization != null ? v.Organization.Name : "",
                            City = v.City,
                            EventsCount = v.Events.Count,
                            EventViewsCount = v.Events.Sum(e => _context.EventViews.Count(view => view.EventID == e.EventID)),
                            ReservedTickets = tickets.Count,
                            ReservedTicketValue = tickets.Sum(t => t.Price)
                        };
                    })
                    .OrderByDescending(v => v.EventViewsCount)
                    .ThenByDescending(v => v.ReservedTickets)
                    .ToList()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Reports()
        {
            var model = new AdminReportsViewModel
            {
                Reports = await _context.ContentReports
                    .Include(r => r.ReporterUser)
                    .Include(r => r.Article)
                        .ThenInclude(a => a!.Writer)
                            .ThenInclude(w => w!.User)
                    .Include(r => r.Event)
                        .ThenInclude(e => e!.Venue)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeReportStatus(int reportId, string status)
        {
            var allowedStatuses = new[] { "Open", "Reviewed", "Dismissed", "Action Required" };
            var report = await _context.ContentReports.SingleOrDefaultAsync(r => r.ContentReportID == reportId);

            if (report == null)
            {
                return NotFound();
            }

            if (!allowedStatuses.Contains(status))
            {
                TempData["SuccessMessage"] = LocalizationHelper.T(HttpContext, "Invalid report status.", "Неправильний статус звіту.");
                return RedirectToAction(nameof(Reports));
            }

            report.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = LocalizationHelper.T(HttpContext, "Report status updated.", "Статус звіту оновлено.");
            return RedirectToAction(nameof(Reports));
        }

        [HttpGet]
        public async Task<IActionResult> Profiles()
        {
            var users = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Writer)
                .Include(u => u.Organizer)
                .OrderBy(u => u.Username)
                .Select(u => new AdminProfileRowViewModel
                {
                    UserID = u.UserID,
                    Username = u.Username,
                    Email = u.Email,
                    RoleName = u.Role != null ? u.Role.RoleName : "",
                    HasWriterProfile = u.Writer != null,
                    HasOrganizerProfile = u.Organizer != null
                })
                .ToListAsync();

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> CreateWriterProfile(int? userId)
        {
            await PopulateProfileDropdowns();
            return View(new CreateWriterProfileViewModel { UserID = userId ?? 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateWriterProfile(CreateWriterProfileViewModel model)
        {
            if (await _context.Writers.AnyAsync(w => w.UserID == model.UserID))
            {
                ModelState.AddModelError("", "This user already has a writer profile.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateProfileDropdowns();
                return View(model);
            }

            var user = await _context.Users.Include(u => u.Role).SingleOrDefaultAsync(u => u.UserID == model.UserID);
            var writerRole = await _context.Roles.SingleOrDefaultAsync(r => r.RoleName == "Writer");

            if (user == null || writerRole == null)
            {
                return NotFound();
            }

            _context.Writers.Add(new Writer
            {
                UserID = model.UserID,
                PenName = model.PenName.Trim()
            });

            if (user.Role?.RoleName != "Administrator")
            {
                user.RoleID = writerRole.RoleID;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Writer profile created.";

            return RedirectToAction(nameof(Profiles));
        }

        [HttpGet]
        public async Task<IActionResult> CreateOrganizerProfile()
        {
            await PopulateProfileDropdowns();
            return View(new CreateOrganizerProfileViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrganizerProfile(CreateOrganizerProfileViewModel model)
        {
            var email = (model.Email ?? "").Trim();
            var normalizedEmail = email.ToLower();

            if (!string.IsNullOrEmpty(email))
            {
                var emailAttr = new EmailAddressAttribute();
                if (!emailAttr.IsValid(email))
                {
                    ModelState.AddModelError(nameof(model.Email), LocalizationHelper.T(HttpContext, "Please enter a valid email address.", "Введіть дійсну електронну адресу."));
                }
                else if (await _context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
                {
                    ModelState.AddModelError(nameof(model.Email), LocalizationHelper.T(HttpContext, "This email is already registered.", "Ця електронна адреса вже зареєстрована."));
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateProfileDropdowns();
                return View(model);
            }

            var organizerRole = await _context.Roles.SingleOrDefaultAsync(r => r.RoleName == "Organizer");

            if (organizerRole == null)
            {
                return NotFound();
            }

            var user = new User
            {
                RoleID = organizerRole.RoleID,
                Username = model.Username.Trim(),
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _context.Organizers.Add(new Organizer
            {
                UserID = user.UserID,
                OrganizationID = model.OrganizationID,
                PositionTitle = model.PositionTitle
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Organizer account created.";

            return RedirectToAction(nameof(Profiles));
        }

        private async Task PopulateProfileDropdowns()
        {
            var users = await _context.Users
                .OrderBy(u => u.Username)
                .Select(u => new { u.UserID, Label = u.Username + " (" + u.Email + ")" })
                .ToListAsync();

            var organizations = await _context.Organizations
                .OrderBy(o => o.Name)
                .ToListAsync();

            ViewBag.Users = new SelectList(users, "UserID", "Label");
            ViewBag.Organizations = new SelectList(organizations, "OrganizationID", "Name");
        }
    }
}
