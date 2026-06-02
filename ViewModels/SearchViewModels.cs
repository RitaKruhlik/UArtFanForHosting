namespace UArtFan.ViewModels
{
    public class SearchResultsViewModel
    {
        public string Query { get; set; } = "";
        public List<UArtFan.Models.Event> Events { get; set; } = new();
        public List<UArtFan.Models.Article> Articles { get; set; } = new();
        public List<UArtFan.Models.Venue> Venues { get; set; } = new();
        public List<UArtFan.Models.Organization> Organizations { get; set; } = new();

        public bool HasResults =>
            Events.Any() || Articles.Any() || Venues.Any() || Organizations.Any();
    }
}
