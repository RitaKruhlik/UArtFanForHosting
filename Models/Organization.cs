namespace UArtFan.Models
{
    public class Organization
    {
        public int OrganizationID { get; set; }

        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public string? Description { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Website { get; set; }
        public string? LogoUrl { get; set; }

        public ICollection<Organizer> Organizers { get; set; } = new List<Organizer>();
        public ICollection<Venue> Venues { get; set; } = new List<Venue>();
    }
}