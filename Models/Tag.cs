namespace UArtFan.Models
{
    public class Tag
    {
        public int TagID { get; set; }

        public string TagName { get; set; } = "";

        public ICollection<EventTag> EventTags { get; set; } = new List<EventTag>();
        public ICollection<ArticleTag> ArticleTags { get; set; } = new List<ArticleTag>();
        public ICollection<UserTagPreference> UserTagPreferences { get; set; } = new List<UserTagPreference>();
    }
}
