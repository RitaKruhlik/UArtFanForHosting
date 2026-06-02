using System.ComponentModel.DataAnnotations;

namespace UArtFan.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalWriters { get; set; }
        public int TotalOrganizers { get; set; }
        public int TotalOrganizations { get; set; }
        public int TotalVenues { get; set; }
        public int TotalEvents { get; set; }
        public int TotalArticles { get; set; }
        public int TotalTicketReservations { get; set; }
        public int TotalReservedTickets { get; set; }
        public int TotalCancelledTickets { get; set; }
        public decimal ReservedTicketValue { get; set; }
    }

    public class AdminProfileRowViewModel
    {
        public int UserID { get; set; }
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string RoleName { get; set; } = "";
        public bool HasWriterProfile { get; set; }
        public bool HasOrganizerProfile { get; set; }
    }

    public class AdminReportsViewModel
    {
        public List<UArtFan.Models.ContentReport> Reports { get; set; } = new();
    }

    public class AdminAnalyticsViewModel
    {
        public List<ArticleReportRowViewModel> ArticleReports { get; set; } = new();
        public List<EventReportRowViewModel> EventReports { get; set; } = new();
        public List<OrganizationReportRowViewModel> OrganizationReports { get; set; } = new();
        public List<VenueReportRowViewModel> VenueReports { get; set; } = new();
    }

    public class ArticleReportRowViewModel
    {
        public string Title { get; set; } = "";
        public string Writer { get; set; } = "";
        public int ViewsCount { get; set; }
        public int LikesCount { get; set; }
        public int CommentsCount { get; set; }
    }

    public class EventReportRowViewModel
    {
        public string Title { get; set; } = "";
        public string Organization { get; set; } = "";
        public string Venue { get; set; } = "";
        public int ViewsCount { get; set; }
        public int ReservedTickets { get; set; }
        public decimal ReservedTicketValue { get; set; }
    }

    public class OrganizationReportRowViewModel
    {
        public string Organization { get; set; } = "";
        public int VenuesCount { get; set; }
        public int EventsCount { get; set; }
        public int EventViewsCount { get; set; }
        public int ReservedTickets { get; set; }
        public decimal ReservedTicketValue { get; set; }
    }

    public class VenueReportRowViewModel
    {
        public string Venue { get; set; } = "";
        public string Organization { get; set; } = "";
        public string City { get; set; } = "";
        public int EventsCount { get; set; }
        public int EventViewsCount { get; set; }
        public int ReservedTickets { get; set; }
        public decimal ReservedTicketValue { get; set; }
    }

    public class CreateWriterProfileViewModel
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Please choose a user.")]
        public int UserID { get; set; }

        [Required]
        public string PenName { get; set; } = "";
    }

    public class CreateOrganizerProfileViewModel
    {
        [Required]
        public string Username { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Please choose an organization.")]
        public int OrganizationID { get; set; }

        public string? PositionTitle { get; set; }
    }

    public class CreateOrganizationViewModel
    {
        [Required]
        public string Name { get; set; } = "";

        [Required]
        public string Type { get; set; } = "";

        public string? Description { get; set; }

        [EmailAddress]
        public string? Email { get; set; }

        public string? Phone { get; set; }
        public string? Website { get; set; }
        public string? LogoUrl { get; set; }
    }
}
