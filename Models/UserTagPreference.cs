namespace UArtFan.Models
{
    public class UserTagPreference
    {
        public int UserID { get; set; }
        public User? User { get; set; }

        public int TagID { get; set; }
        public Tag? Tag { get; set; }

        public double Score { get; set; }
    }
}
