namespace UArtFan.Models
{
    public class Venue
    {
        public int VenueID { get; set; }

        public int OrganizationID { get; set; }
        public Organization? Organization { get; set; }

        public string Name { get; set; } = "";
        public string City { get; set; } = "";
        public string Address { get; set; } = "";

        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        public string? Description { get; set; }
        public string? ImageUrl { get; set; }

        public ICollection<Event> Events { get; set; } = new List<Event>();
    }
}