namespace UArtFan.Models
{
    public class UserOnboarding
    {
        public int UserID { get; set; }
        public User? User { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? SkippedAt { get; set; }
    }
}
