namespace UArtFan.Models
{
    public class Organizer
    {
        public int OrganizerID { get; set; }

        public int UserID { get; set; }
        public User? User { get; set; }

        public int OrganizationID { get; set; }
        public Organization? Organization { get; set; }

        public string? PositionTitle { get; set; }

        public ICollection<Event> Events { get; set; } = new List<Event>();
    }
}