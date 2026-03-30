using System;
using System.ComponentModel.DataAnnotations;

namespace MyWebApp.Models
{
    public class Payment
    {
        public int Id { get; set; }

        public string MerchantOid { get; set; }

        public int? OrderId { get; set; }
        public Order Order { get; set; }

        [MaxLength(50)]
        public string PaymentProvider { get; set; } = "PayTR";

        [MaxLength(100)]
        public string? TransactionId { get; set; }

        [MaxLength(20)]
        public string PaymentType { get; set; }

        [MaxLength(20)]
        public string Status { get; set; }

        [MaxLength(10)]
        public string Currency { get; set; } = "TL";

        public decimal PaidAmount { get; set; }

        public DateTime? PaidAt { get; set; }

        public string RawData { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public static Payment FromPayTRCallback(string merchant_oid, string payment_id, string payment_type, string status, string total_amount, string rawJson)
        {
            return new Payment
            {
                MerchantOid = merchant_oid,
                TransactionId = payment_id,
                PaymentType = payment_type,
                Status = status,
                PaidAmount = decimal.TryParse(total_amount, out var amount) ? amount / 100 : 0,
                PaidAt = status == "success" ? DateTime.Now : null,
                RawData = rawJson
            };
        }
    }
}