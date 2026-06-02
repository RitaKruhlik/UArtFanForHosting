namespace UArtFan.Models
{
    public class ArticleView
    {
        public int ArticleViewID { get; set; }
        public int? UserID { get; set; }
        public User? User { get; set; }
        public int ArticleID { get; set; }
        public Article? Article { get; set; }
        public DateTime ViewedAt { get; set; } = DateTime.Now;
    }
}
