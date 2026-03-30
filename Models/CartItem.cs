using System;

namespace MyWebApp.Models
{
    public class CartItem
    {
        public int Id { get; set; }
        public int? UserId { get; set; }  // ← Nullable oldu        
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public Product Product { get; set; }
        public string? SessionId { get; set; }
    }
}