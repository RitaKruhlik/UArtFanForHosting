using System.ComponentModel.DataAnnotations;

namespace UArtFan.Models
{
    public class ArticleComment
    {
        [Key]
        public int CommentID { get; set; }

        public int ArticleID { get; set; }
        public Article? Article { get; set; }

        public int UserID { get; set; }
        public User? User { get; set; }

        public string CommentText { get; set; } = "";

        public DateTime PostedAt { get; set; } = DateTime.Now;
    }
}