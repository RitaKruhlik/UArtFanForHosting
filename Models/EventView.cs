namespace UArtFan.Models
{
    public class EventView
    {
        public int EventViewID { get; set; }
        public int? UserID { get; set; }
        public User? User { get; set; }
        public int EventID { get; set; }
        public Event? Event { get; set; }
        public DateTime ViewedAt { get; set; } = DateTime.Now;
    }
}
