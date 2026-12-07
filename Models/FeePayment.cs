using System;

namespace edu_manage.Models
{
    public class FeePayment
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;

        // e.g. "November 2026"
        public string PaymentMonth { get; set; } = string.Empty;
        public decimal Amount { get; set; } = 1500;

        // "bKash" | "Nagad" | "Rocket" | "Card"
        public string PaymentMethod { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;

        public DateTime PaidAt { get; set; } = DateTime.UtcNow;
        public bool IsVerified { get; set; } = false; // Manager verifies
        public string ManagerNote { get; set; } = string.Empty;
    }
}
