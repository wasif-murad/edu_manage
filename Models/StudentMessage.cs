using System;
using System.ComponentModel.DataAnnotations;

namespace edu_manage.Models
{
    public class StudentMessage
    {
        public int Id { get; set; }

        [Required]
        public string SenderId { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string SenderRole { get; set; } = string.Empty; // "Student" or "Manager"

        [Required]
        public int CompanyId { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Body { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        // If this is a reply, link to parent message
        public int? ParentMessageId { get; set; }
        public StudentMessage? ParentMessage { get; set; }
    }
}
