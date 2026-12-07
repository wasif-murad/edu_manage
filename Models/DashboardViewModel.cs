using System.Collections.Generic;

namespace edu_manage.Models
{
    public class DashboardViewModel
    {
        public string CurrentUserFullName { get; set; } = string.Empty;
        public string CurrentUserEmail { get; set; } = string.Empty;
        public string CurrentUserRole { get; set; } = string.Empty;
        public string CurrentUserCompany { get; set; } = string.Empty;
        public string CurrentUserId { get; set; } = string.Empty;

        public bool IsAdmin => CurrentUserRole.Equals("Admin", System.StringComparison.OrdinalIgnoreCase);
        public bool IsManager => CurrentUserRole.Equals("Manager", System.StringComparison.OrdinalIgnoreCase);
        public bool IsTeacher => CurrentUserRole.Equals("Teacher", System.StringComparison.OrdinalIgnoreCase);
        public bool IsStudent => CurrentUserRole.Equals("Student", System.StringComparison.OrdinalIgnoreCase) || (!IsAdmin && !IsManager && !IsTeacher);
        public bool CanManage => IsAdmin || IsManager;

        // Admin & Manager Global PostgreSQL Tables Data
        public List<Company> Companies { get; set; } = new();
        public List<ApplicationRole> Roles { get; set; } = new();
        public List<UserDisplayItem> Users { get; set; } = new();

        // Branch-Specific Data (for Student, Teacher, Branch Manager)
        public Company? BranchCompany { get; set; }
        public List<UserDisplayItem> BranchStudents { get; set; } = new();
        public List<UserDisplayItem> BranchTeachers { get; set; } = new();

        // Student Specific Academic Data
        public List<StudentCourseItem> StudentCourses { get; set; } = new();
        public List<StudentExamResultItem> StudentExamResults { get; set; } = new();
        public List<InstituteNoticeItem> InstituteNotices { get; set; } = new();

        // Student Monthly Review Status
        public bool HasSubmittedMonthlyReview { get; set; }
        public StudentMonthlyReview? CurrentMonthReview { get; set; }
        public List<StudentMonthlyReview> StudentReviewHistory { get; set; } = new();

        // Manager & Admin Review Analytics
        public List<StudentMonthlyReview> BranchReviewReports { get; set; } = new();
        public double BranchCoachingAvgRating { get; set; } = 5.0;
        public double BranchTeacherAvgRating { get; set; } = 5.0;
        public int PendingReviewCount { get; set; }

        // Teacher Specific Academic Data
        public List<TeacherScheduleItem> TeacherSchedules { get; set; } = new();

        // Monthly Tuition Fee & Portal Blocking Status
        public bool IsPortalBlocked { get; set; }
        public int FeeUnpaidMonths { get; set; }
        public decimal FeeAmountPerMonth { get; set; } = 1500m;
        public decimal TotalDueAmount { get; set; } = 0m;
        public List<string> UnpaidMonthNames { get; set; } = new();
        public List<string> OverdueMonthNames { get; set; } = new();
        public FeePayment? CurrentMonthFeePayment { get; set; }
        public List<FeePayment> StudentFeeHistory { get; set; } = new();
        public List<FeePayment> BranchFeePayments { get; set; } = new();

        // Messaging
        public List<StudentMessage> MyMessages { get; set; } = new();         // Student: own messages
        public List<StudentMessage> InboxMessages { get; set; } = new();      // Manager: all branch messages
    }

    public class UserDisplayItem
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
    }

    public class UserDetailsViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int? CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyEmail { get; set; } = string.Empty;
        public string CompanyAddress { get; set; } = string.Empty;
        public bool EmailConfirmed { get; set; }
    }

    public class StudentCourseItem
    {
        public string SubjectName { get; set; } = string.Empty;
        public string SubjectCode { get; set; } = string.Empty;
        public string TeacherName { get; set; } = string.Empty;
        public string Schedule { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public int ProgressPercent { get; set; }
        public string BadgeColor { get; set; } = "primary";
    }

    public class StudentExamResultItem
    {
        public string ExamTitle { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public int MarksObtained { get; set; }
        public int TotalMarks { get; set; }
        public string Grade { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
        public string RankInBatch { get; set; } = string.Empty;
    }

    public class InstituteNoticeItem
    {
        public string Title { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsUrgent { get; set; }
    }

    public class TeacherScheduleItem
    {
        public string BatchName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Timing { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public int TotalStudents { get; set; }
        public string DayOfWeek { get; set; } = string.Empty;
    }
}
