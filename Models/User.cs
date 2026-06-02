namespace UArtFan.Models
{
    public class User
    {
        public int UserID { get; set; }

        public int RoleID { get; set; }
        public Role? Role { get; set; }

        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public UserProfile? UserProfile { get; set; }
        public Organizer? Organizer { get; set; }
        public Writer? Writer { get; set; }

        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
        public ICollection<ArticleLike> ArticleLikes { get; set; } = new List<ArticleLike>();
        public ICollection<ArticleComment> ArticleComments { get; set; } = new List<ArticleComment>();
        public ICollection<UserTagPreference> UserTagPreferences { get; set; } = new List<UserTagPreference>();
        public UserOnboarding? UserOnboarding { get; set; }
    }
}
