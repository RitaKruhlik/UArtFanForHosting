using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace UArtFan.ViewModels
{
    public class OrganizerDashboardViewModel
    {
        public string OrganizationName { get; set; } = "";
        public string? PositionTitle { get; set; }
        public int TotalEvents { get; set; }
        public int TotalVenues { get; set; }
        public int TotalTicketReservations { get; set; }
        public decimal ReservedTicketValue { get; set; }
        public List<UArtFan.Models.Event> RecentEvents { get; set; } = new();
        public List<UArtFan.Models.Ticket> RecentReservations { get; set; } = new();
    }

    public class OrganizerEventFormViewModel
    {
        public int EventID { get; set; }

        [Required]
        public string Title { get; set; } = "";

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Please choose a venue.")]
        public int VenueID { get; set; }

        [Required]
        public string City { get; set; } = "";

        [Required]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Required]
        public DateTime EndDate { get; set; } = DateTime.Today;

        [Range(0, 999999)]
        public decimal Price { get; set; }

        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public IFormFile? ImageFile { get; set; }
        public string? CroppedImageData { get; set; }
        public List<int> TagIDs { get; set; } = new();
    }

    public class OrganizerVenueFormViewModel
    {
        public int VenueID { get; set; }

        [Required]
        public string Name { get; set; } = "";

        [Required]
        public string City { get; set; } = "";

        [Required]
        public string Address { get; set; } = "";

        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public IFormFile? ImageFile { get; set; }
    }

    public class OrganizerReportRowViewModel
    {
        public string EventTitle { get; set; } = "";
        public string Venue { get; set; } = "";
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int ReservedCount { get; set; }
        public int UsedCount { get; set; }
        public int CancelledCount { get; set; }
        public int ExpiredCount { get; set; }
        public int ViewsCount { get; set; }
        public decimal ReservedTicketValue { get; set; }
    }

    public class OrganizerAnalyticsViewModel
    {
        public int TotalEvents { get; set; }
        public int TotalReservations { get; set; }
        public int TotalViews { get; set; }
        public int TotalReserved { get; set; }
        public int TotalCancelled { get; set; }
        public decimal ReservedTicketValue { get; set; }
        public string TopEventTitle { get; set; } = "No exhibitions yet";
        public List<OrganizerReportRowViewModel> Rows { get; set; } = new();
    }

    public class OrganizerReportsViewModel
    {
        public List<UArtFan.Models.ContentReport> Reports { get; set; } = new();
    }
}
