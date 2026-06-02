namespace UArtFan.Models
{
    public class ContentReport
    {
        public int ContentReportID { get; set; }

        public int ReporterUserID { get; set; }
        public User? ReporterUser { get; set; }

        public int? ArticleID { get; set; }
        public Article? Article { get; set; }

        public int? EventID { get; set; }
        public Event? Event { get; set; }

        public string ContentType { get; set; } = "";
        public string Category { get; set; } = "";
        public string Reason { get; set; } = "";
        public string Status { get; set; } = "Open";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
