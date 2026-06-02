// CONTROLLER - ticket purchase and ticket PDF generation
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QRCoder;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.Services;

namespace UArtFan.Controllers
{
    public class TicketsController : Controller
    {
        private const string UserIdSessionKey = "UserID";
        private const string RoleNameSessionKey = "RoleName";

        private readonly AppDbContext _context;
        private readonly RecommendationService _recommendations;

        public TicketsController(AppDbContext context, RecommendationService recommendations)
        {
            _context = context;
            _recommendations = recommendations;
        }

        [HttpPost("Tickets/Reserve/{eventId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reserve(int eventId, DateTime ticketDate, int quantity = 1)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var selectedEvent = await _context.Events
                .Include(e => e.Venue)
                .SingleOrDefaultAsync(e => e.EventID == eventId);

            if (selectedEvent == null)
            {
                return NotFound();
            }

            if (selectedEvent.Price <= 0)
            {
                TempData["ErrorMessage"] = "This exhibition is free, so no ticket reservation is needed.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            var selectedTicketDate = ticketDate.Date;
            if (selectedTicketDate < DateTime.Today)
            {
                TempData["ErrorMessage"] = "You cannot reserve a ticket for a date that has already passed.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            if (selectedTicketDate < selectedEvent.StartDate.Date || selectedTicketDate > selectedEvent.EndDate.Date)
            {
                TempData["ErrorMessage"] = "Please choose a ticket day within the exhibition dates.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            quantity = Math.Clamp(quantity, 1, 10);

            for (var i = 0; i < quantity; i++)
            {
                _context.Tickets.Add(new Ticket
                {
                    EventID = selectedEvent.EventID,
                    UserID = userId.Value,
                    ReservationDate = selectedTicketDate,
                    Price = selectedEvent.Price,
                    Status = "Reserved",
                    QR_Code = Guid.NewGuid().ToString()
                });
            }

            await _context.SaveChangesAsync();
            await _recommendations.AddPreferenceScoreForEvent(userId.Value, selectedEvent.EventID, 4);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = quantity == 1
                ? "Ticket reserved successfully."
                : $"{quantity} tickets reserved successfully.";

            return RedirectToAction(nameof(MyTickets));
        }

        [HttpGet]
        public async Task<IActionResult> MyTickets()
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var tickets = await _context.Tickets
                .Include(t => t.Event)
                    .ThenInclude(e => e!.Venue)
                .Where(t => t.UserID == userId.Value)
                .OrderBy(t => t.ReservationDate)
                .ToListAsync();

            return View(tickets);
        }

        [HttpPost("Tickets/Cancel/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var ticket = await _context.Tickets.SingleOrDefaultAsync(t => t.TicketID == id);

            if (ticket == null)
            {
                return NotFound();
            }

            var roleName = HttpContext.Session.GetString(RoleNameSessionKey);
            var canCancelTicket = ticket.UserID == userId.Value || roleName == "Administrator";

            if (!canCancelTicket)
            {
                TempData["ErrorMessage"] = "You can only cancel your own tickets.";
                return RedirectToAction(nameof(MyTickets));
            }

            ticket.Status = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Ticket cancelled.";
            return RedirectToAction(nameof(MyTickets));
        }

        [HttpPost("Tickets/Remove/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var ticket = await _context.Tickets.SingleOrDefaultAsync(t => t.TicketID == id);

            if (ticket == null)
            {
                return NotFound();
            }

            var roleName = HttpContext.Session.GetString(RoleNameSessionKey);
            var canRemoveTicket = ticket.UserID == userId.Value || roleName == "Administrator";

            if (!canRemoveTicket)
            {
                TempData["ErrorMessage"] = "You can only remove your own tickets.";
                return RedirectToAction(nameof(MyTickets));
            }

            if (ticket.Status != "Cancelled")
            {
                TempData["SuccessMessage"] = "Only cancelled tickets can be removed.";
                return RedirectToAction(nameof(MyTickets));
            }

            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cancelled ticket removed.";
            return RedirectToAction(nameof(MyTickets));
        }

        private static string GetEventHours(Event? eventItem)
        {
            if (eventItem == null ||
                (eventItem.StartDate.TimeOfDay == TimeSpan.Zero && eventItem.EndDate.TimeOfDay == TimeSpan.Zero))
            {
                return "Hours to be announced";
            }

            return $"{eventItem.StartDate:HH:mm} - {eventItem.EndDate:HH:mm}";
        }

        [HttpGet("Tickets/QrCode/{id:int}")]
        public async Task<IActionResult> QrCode(int id)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var ticket = await _context.Tickets
                .SingleOrDefaultAsync(t => t.TicketID == id);

            if (ticket == null)
            {
                return NotFound();
            }

            var roleName = HttpContext.Session.GetString(RoleNameSessionKey);
            var canViewTicket = ticket.UserID == userId.Value || roleName == "Administrator";

            if (!canViewTicket)
            {
                TempData["ErrorMessage"] = "You can only view your own ticket QR codes.";
                return RedirectToAction(nameof(MyTickets));
            }

            var qrContent = string.Join(Environment.NewLine, new[]
            {
                "UArtFan Ticket",
                $"TicketID: {ticket.TicketID}",
                $"EventID: {ticket.EventID}",
                $"UserID: {ticket.UserID}",
                $"Code: {ticket.QR_Code}"
            });

            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(qrContent, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new PngByteQRCode(qrData);
            var qrBytes = qrCode.GetGraphic(8);

            return File(qrBytes, "image/png");
        }

        [HttpGet("Tickets/Download/{id:int}")]
        public async Task<IActionResult> Download(int id)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var ticket = await _context.Tickets
                .Include(t => t.Event)
                    .ThenInclude(e => e!.Venue)
                .SingleOrDefaultAsync(t => t.TicketID == id);

            if (ticket == null)
            {
                return NotFound();
            }

            var roleName = HttpContext.Session.GetString(RoleNameSessionKey);
            var canDownloadTicket = ticket.UserID == userId.Value || roleName == "Administrator";

            if (!canDownloadTicket)
            {
                TempData["ErrorMessage"] = "You can only download your own tickets.";
                return RedirectToAction(nameof(MyTickets));
            }

            if (ticket.Status == "Cancelled")
            {
                TempData["SuccessMessage"] = "Cancelled tickets cannot be downloaded.";
                return RedirectToAction(nameof(MyTickets));
            }

            QuestPDF.Settings.License = LicenseType.Community;

            var qrBytes = GenerateQrCodeBytes(ticket);
            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(36);
                    page.Size(PageSizes.A4);
                    page.DefaultTextStyle(text => text.FontSize(12).FontFamily("Arial"));

                    page.Header()
                        .Text("UArtFan Ticket")
                        .FontSize(28)
                        .Bold()
                        .FontColor(Colors.BlueGrey.Darken3);

                    page.Content().PaddingTop(24).Row(row =>
                    {
                        row.ConstantItem(170).Image(qrBytes);
                        row.RelativeItem().PaddingLeft(24).Column(column =>
                        {
                            column.Spacing(8);
                            column.Item().Text(ticket.Event?.Title ?? "Exhibition").FontSize(22).Bold();
                            column.Item().Text($"Ticket date: {ticket.ReservationDate:MMM dd, yyyy}").Bold();
                            column.Item().Text($"Exhibition: {ticket.Event?.StartDate:MMM dd, yyyy} - {ticket.Event?.EndDate:MMM dd, yyyy}");
                            column.Item().Text($"Opening hours: {GetEventHours(ticket.Event)}");
                            column.Item().Text($"Venue: {ticket.Event?.Venue?.Name}");
                            column.Item().Text($"Address: {ticket.Event?.Venue?.Address}, {ticket.Event?.Venue?.City}");
                            column.Item().Text($"Price: {FormatPrice(ticket.Price)}").Bold();
                            column.Item().Text($"Status: {ticket.Status}").Bold();
                            column.Item().Text($"QR code: {ticket.QR_Code}");
                        });
                    });

                    page.Footer()
                        .AlignCenter()
                        .Text("Ticket means reservation, not payment.");
                });
            }).GeneratePdf();

            return File(pdfBytes, "application/pdf", $"UArtFan-ticket-{ticket.TicketID}.pdf");
        }

        private static byte[] GenerateQrCodeBytes(Ticket ticket)
        {
            var qrContent = string.Join(Environment.NewLine, new[]
            {
                "UArtFan Ticket",
                $"TicketID: {ticket.TicketID}",
                $"EventID: {ticket.EventID}",
                $"UserID: {ticket.UserID}",
                $"Code: {ticket.QR_Code}"
            });

            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(qrContent, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new PngByteQRCode(qrData);

            return qrCode.GetGraphic(8);
        }

        private static string FormatPrice(decimal price)
        {
            return price <= 0 ? "Free" : $"{price:0.##} hryvnia";
        }
    }
}
