using System;
using System.ComponentModel.DataAnnotations;

namespace edu_manage.Models
{
    public class MonthlyAssessment
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required(ErrorMessage = "Month and Year is required.")]
        [Display(Name = "Assessment Month")]
        public string MonthYear { get; set; } = "November 2026";

        // 1. Coaching Center Assessment
        [Required(ErrorMessage = "Please select the best coaching center.")]
        [Display(Name = "Best Coaching Institute")]
        public int CompanyId { get; set; }

        public string CompanyName { get; set; } = string.Empty;

        [Range(1.0, 5.0, ErrorMessage = "Rating must be between 1.0 and 5.0")]
        [Display(Name = "Coaching Performance Rating (out of 5)")]
        public double CompanyRating { get; set; } = 4.9;

        [Required(ErrorMessage = "Admin remarks for coaching center is required.")]
        [Display(Name = "Admin Assessment Remarks for Coaching")]
        [DataType(DataType.MultilineText)]
        public string CompanyRemarks { get; set; } = string.Empty;

        // 2. Teacher & Subject Assessment
        [Required(ErrorMessage = "Teacher Name is required.")]
        [Display(Name = "Best Subject Teacher")]
        public string TeacherName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Subject is required.")]
        [Display(Name = "Best Subject Taught")]
        public string Subject { get; set; } = string.Empty;

        [Range(1.0, 5.0, ErrorMessage = "Rating must be between 1.0 and 5.0")]
        [Display(Name = "Teacher Review Rating (out of 5)")]
        public double TeacherRating { get; set; } = 4.95;

        [Required(ErrorMessage = "Admin remarks for teacher is required.")]
        [Display(Name = "Admin Assessment Remarks for Teacher")]
        [DataType(DataType.MultilineText)]
        public string TeacherRemarks { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
