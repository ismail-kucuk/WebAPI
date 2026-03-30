using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyWebApp.Models
{
    public class DeliveryAddress
    {
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; }

        public string? Email { get; set; }
        public string? SessionId { get; set; }

        [Required]
        public string Street { get; set; } // Örn: Atatürk Mahallesi

        [Required]
        public string District { get; set; } // İlçe

        [Required]
        public string City { get; set; } // İl

        [Required]
        public string PhoneNumber { get; set; }

        public int? UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }
    }
}