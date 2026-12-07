using System;
using System.ComponentModel.DataAnnotations;

namespace edu_manage.Models
{
    public class StudentMonthlyReview
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        // Student Info
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;

        // Coaching Branch Info
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Review Month is required.")]
        [Display(Name = "Evaluation Month")]
        public string ReviewMonth { get; set; } = DateTime.Now.ToString("MMMM yyyy");

        // 1. Coaching Center Evaluation
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Coaching Institute Overall Rating")]
        public int CoachingRating { get; set; } = 5;

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Classroom & Study Facilities")]
        public int EnvironmentRating { get; set; } = 5;

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Model Test & Question Quality")]
        public int ExamQualityRating { get; set; } = 5;

        [Required(ErrorMessage = "Please write your review feedback regarding the coaching center.")]
        [Display(Name = "Coaching Center Feedback / Suggestions")]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = "Feedback must be between 10 and 1000 characters.")]
        public string CoachingFeedback { get; set; } = string.Empty;

        // 2. Teacher Performance Evaluation
        [Required(ErrorMessage = "Please select or specify the teacher you are evaluating.")]
        [Display(Name = "Evaluated Teacher")]
        public string TeacherName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select or specify the subject.")]
        [Display(Name = "Subject Taught")]
        public string Subject { get; set; } = string.Empty;

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Conceptual Clarity & Explanation")]
        public int TeacherClarityRating { get; set; } = 5;

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Student Care & Doubt Solving")]
        public int TeacherSupportRating { get; set; } = 5;

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Overall Teacher Performance")]
        public int TeacherOverallRating { get; set; } = 5;

        [Required(ErrorMessage = "Please write your comments regarding the teacher's teaching style and support.")]
        [Display(Name = "Teacher Review Remarks")]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = "Feedback must be between 10 and 1000 characters.")]
        public string TeacherFeedback { get; set; } = string.Empty;

        // Status & Manager Action
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsViewedByManager { get; set; } = false;
        public string? ManagerNote { get; set; }
        public DateTime? ManagerViewedAt { get; set; }
    }
}
