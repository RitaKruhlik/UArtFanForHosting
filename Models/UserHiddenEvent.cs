namespace UArtFan.Models
{
    public class UserHiddenEvent
    {
        public int UserID { get; set; }
        public User? User { get; set; }
        public int EventID { get; set; }
        public Event? Event { get; set; }
        public DateTime HiddenAt { get; set; } = DateTime.Now;
    }
}
