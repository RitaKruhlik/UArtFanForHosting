namespace UArtFan.Models
{
    public class Writer
    {
        public int WriterID { get; set; }

        public int UserID { get; set; }
        public User? User { get; set; }

        public string PenName { get; set; } = "";

        public ICollection<Article> Articles { get; set; } = new List<Article>();
    }
}