using System.ComponentModel.DataAnnotations;

namespace UArtFan.Models
{
    public class UserProfile
    {
        [Key]
        public int ProfileID { get; set; }

        public int UserID { get; set; }
        public User? User { get; set; }

        public string? Bio { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Location { get; set; }
    }
}