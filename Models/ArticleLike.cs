namespace UArtFan.Models
{
    public class ArticleLike
    {
        public int UserID { get; set; }
        public User? User { get; set; }

        public int ArticleID { get; set; }
        public Article? Article { get; set; }

        public DateTime LikedAt { get; set; } = DateTime.Now;
    }
}