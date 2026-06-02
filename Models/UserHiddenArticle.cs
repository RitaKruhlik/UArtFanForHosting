namespace UArtFan.Models
{
    public class UserHiddenArticle
    {
        public int UserID { get; set; }
        public User? User { get; set; }
        public int ArticleID { get; set; }
        public Article? Article { get; set; }
        public DateTime HiddenAt { get; set; } = DateTime.Now;
    }
}
