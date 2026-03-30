using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace MyWebApp.Models
{
    public class Order
    {
        public int Id { get; set; }

        [ForeignKey("User")]
        public int? UserId { get; set; } // ❗ NULL olabilir hale getir
        public User User { get; set; }
        public string? SessionId { get; set; } // ❗ NULL olabilir hale getir

        public DateTime OrderDate { get; set; }

        public ICollection<OrderItem> OrderItems { get; set; }

        public decimal TotalAmount { get; set; }
        public string MerchantOid { get; set; }

        public string Status { get; set; }

        // Teslimat adresi
        public int? DeliveryAddressId { get; set; }
        public DeliveryAddress DeliveryAddress { get; set; }
    }
}