using System.ComponentModel.DataAnnotations;

namespace UArtFan.Models
{
    public class Ticket
    {
        [Key]
        public int TicketID { get; set; }

        public int EventID { get; set; }
        public Event? Event { get; set; }

        public int UserID { get; set; }
        public User? User { get; set; }

        public DateTime ReservationDate { get; set; } = DateTime.Now;

        public decimal Price { get; set; }

        public string Status { get; set; } = "Reserved";

        public string QR_Code { get; set; } = "";
    }
}
