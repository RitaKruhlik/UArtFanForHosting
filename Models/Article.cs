namespace UArtFan.Models
{
    public class Article
    {
        public int ArticleID { get; set; }

        public int WriterID { get; set; }
        public Writer? Writer { get; set; }

        public int? EventID { get; set; }
        public Event? Event { get; set; }

        public string Title { get; set; } = "";
        public string? ImageUrl { get; set; }
        public string ArticleText { get; set; } = "";

        public DateTime PublishedAt { get; set; } = DateTime.Now;

        public ICollection<ArticleTag> ArticleTags { get; set; } = new List<ArticleTag>();
        public ICollection<ArticleLike> ArticleLikes { get; set; } = new List<ArticleLike>();
        public ICollection<ArticleComment> ArticleComments { get; set; } = new List<ArticleComment>();
    }
}
