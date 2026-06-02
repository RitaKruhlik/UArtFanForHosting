// MODEL - event data and relationships for exhibitions
namespace UArtFan.Models
{
    public class Event
    {
        public int EventID { get; set; }

        public int OrganizerID { get; set; }
        public Organizer? Organizer { get; set; }

        public int VenueID { get; set; }
        public Venue? Venue { get; set; }

        public string Title { get; set; } = "";
        public string City { get; set; } = "";

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public decimal Price { get; set; }

        public string? Description { get; set; }
        public string? ImageUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<EventTag> EventTags { get; set; } = new List<EventTag>();
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
        public ICollection<Article> Articles { get; set; } = new List<Article>();
    }
}
