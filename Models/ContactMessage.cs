using System;
using System.ComponentModel.DataAnnotations;

namespace MyWebApp.Models
{
    public class ContactMessage
    {
        public int Id { get; set; }

        [StringLength(100)]
        public string? Name { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
        public string? Email { get; set; }

        public string? OrderNumber { get; set; }

        [StringLength(100)]
        public string? Subject { get; set; }

        [StringLength(1000)]
        public string? Message { get; set; }

        public DateTime? CreatedAt { get; set; }
        public bool IsReplied { get; set; } = false;
    }
}