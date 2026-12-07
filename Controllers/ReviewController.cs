using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using edu_manage.Data;
using edu_manage.Models;
using edu_manage.Services;

namespace edu_manage.Controllers
{
    [Authorize]
    public class ReviewController : Controller
    {
        private readonly StudentReviewService _reviewService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ReviewController(
            StudentReviewService reviewService,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _reviewService = reviewService;
            _userManager = userManager;
            _context = context;
        }

        // =====================================================================
        // 1. STUDENT ACTION: Submit Monthly Review for Coaching & Teachers
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Submit()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var currentMonth = DateTime.Now.ToString("MMMM yyyy");
            var existingReview = await _reviewService.GetStudentReviewForMonthAsync(currentUser.Id, currentMonth);

            if (existingReview != null)
            {
                ViewBag.AlreadySubmitted = true;
                ViewBag.ExistingReview = existingReview;
            }
            else
            {
                ViewBag.AlreadySubmitted = false;
            }

            // Get Coaching Institute Name
            string companyName = "EduManage Coaching Institute";
            int companyId = currentUser.CompanyId ?? 1;

            if (currentUser.CompanyId.HasValue)
            {
                var company = await _context.Companies.FindAsync(currentUser.CompanyId.Value);
                if (company != null)
                {
                    companyName = company.CompanyName;
                }
            }

            // Load teachers in this branch
            var teachers = new List<string>();
            if (currentUser.CompanyId.HasValue)
            {
                var branchTeachers = await _userManager.Users
                    .Where(u => u.CompanyId == currentUser.CompanyId.Value)
                    .ToListAsync();

                foreach (var t in branchTeachers)
                {
                    if (await _userManager.IsInRoleAsync(t, "Teacher"))
                    {
                        teachers.Add(t.FullName);
                    }
                }
            }

            // Default faculty if none registered in branch yet
            if (!teachers.Any())
            {
                teachers.AddRange(new[]
                {
                    "Prof. Rafiqul Islam (Higher Mathematics)",
                    "Dr. Nusrat Jahan (Physics)",
                    "Engr. Tanvir Ahmed (Engineering Mechanics)",
                    "Fatima Rahman, MA (English for Admission)",
                    "Mahmudul Hasan, B.Sc. (ICT)"
                });
            }

            ViewBag.Teachers = teachers;
            ViewBag.CompanyName = companyName;
            ViewBag.CurrentMonth = currentMonth;

            var model = new StudentMonthlyReview
            {
                StudentId = currentUser.Id,
                StudentName = currentUser.FullName,
                StudentEmail = currentUser.Email ?? "",
                CompanyId = companyId,
                CompanyName = companyName,
                ReviewMonth = currentMonth,
                CoachingRating = 5,
                EnvironmentRating = 5,
                ExamQualityRating = 5,
                TeacherOverallRating = 5,
                TeacherClarityRating = 5,
                TeacherSupportRating = 5
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(StudentMonthlyReview model)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Check if already submitted for this month
            var already = await _reviewService.HasStudentReviewedAsync(currentUser.Id, model.ReviewMonth);
            if (already)
            {
                TempData["ErrorMessage"] = $"You have already submitted a performance review for {model.ReviewMonth}.";
                return RedirectToAction("Submit");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.AlreadySubmitted = false;
                ViewBag.CurrentMonth = model.ReviewMonth;
                ViewBag.CompanyName = model.CompanyName;
                ViewBag.Teachers = new List<string>
                {
                    "Prof. Rafiqul Islam (Higher Mathematics)",
                    "Dr. Nusrat Jahan (Physics)",
                    "Engr. Tanvir Ahmed (Engineering Mechanics)",
                    "Fatima Rahman, MA (English for Admission)",
                    "Mahmudul Hasan, B.Sc. (ICT)"
                };
                return View(model);
            }

            // Ensure proper binding
            model.StudentId = currentUser.Id;
            model.StudentName = currentUser.FullName;
            model.StudentEmail = currentUser.Email ?? "";
            model.CreatedAt = DateTime.UtcNow;

            if (currentUser.CompanyId.HasValue)
            {
                model.CompanyId = currentUser.CompanyId.Value;
                var company = await _context.Companies.FindAsync(currentUser.CompanyId.Value);
                if (company != null)
                {
                    model.CompanyName = company.CompanyName;
                }
            }

            await _reviewService.AddReviewAsync(model);

            TempData["SuccessMessage"] = $"Thank you, {currentUser.FullName}! Your monthly evaluation report for {model.ReviewMonth} has been submitted directly to your Branch Manager.";
            return RedirectToAction("Dashboard", "Home");
        }

        // =====================================================================
        // 2. MANAGER & ADMIN ACTION: View Student Monthly Review Reports
        // =====================================================================
        [Authorize(Roles = "Manager,Admin")]
        [HttpGet]
        public async Task<IActionResult> ManagerReports(string? month, string? teacher)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
            var isManager = await _userManager.IsInRoleAsync(currentUser, "Manager");

            List<StudentMonthlyReview> reviews;

            if (isAdmin)
            {
                // Admin can see reviews across all branches
                reviews = await _reviewService.GetAllReviewsAsync();
            }
            else
            {
                // Manager only sees reviews for their specific coaching branch
                int branchId = currentUser.CompanyId ?? 1;
                reviews = await _reviewService.GetReviewsByCompanyAsync(branchId);
            }

            // Apply filters if provided
            if (!string.IsNullOrEmpty(month) && month != "All")
            {
                reviews = reviews.Where(r => r.ReviewMonth.Equals(month, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (!string.IsNullOrEmpty(teacher) && teacher != "All")
            {
                reviews = reviews.Where(r => r.TeacherName.Contains(teacher, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            // Analytics calculation
            double avgCoaching = reviews.Any() ? reviews.Average(r => r.CoachingRating) : 5.0;
            double avgTeacher = reviews.Any() ? reviews.Average(r => r.TeacherOverallRating) : 5.0;
            int totalReviews = reviews.Count;
            int pendingReviews = reviews.Count(r => !r.IsViewedByManager);

            // Load teacher names dynamically from DB for filter dropdown
            var teacherUsers = await _userManager.Users
                .Where(u => isAdmin || u.CompanyId == currentUser.CompanyId)
                .ToListAsync();
            var teacherNames = new List<string>();
            foreach (var t in teacherUsers)
            {
                if (await _userManager.IsInRoleAsync(t, "Teacher"))
                    teacherNames.Add(t.FullName);
            }
            // Fallback if no teachers in DB yet
            if (!teacherNames.Any())
            {
                teacherNames.AddRange(new[] { "Prof. Rafiqul Islam", "Dr. Nusrat Jahan", "Engr. Tanvir Ahmed" });
            }

            ViewBag.AvgCoaching = avgCoaching;
            ViewBag.AvgTeacher = avgTeacher;
            ViewBag.TotalReviews = totalReviews;
            ViewBag.PendingReviews = pendingReviews;
            ViewBag.IsAdmin = isAdmin;
            ViewBag.CurrentMonthFilter = month ?? "All";
            ViewBag.CurrentTeacherFilter = teacher ?? "All";
            ViewBag.TeacherNames = teacherNames;

            return View(reviews);
        }

        // =====================================================================
        // 3. MANAGER ACTION: Acknowledge & Leave Note on Review
        // =====================================================================
        [Authorize(Roles = "Manager,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Acknowledge(string reviewId, string managerNote)
        {
            if (string.IsNullOrWhiteSpace(managerNote))
            {
                managerNote = "Reviewed and acknowledged by Branch Management. Necessary instructional feedback communicated.";
            }

            await _reviewService.AcknowledgeReviewAsync(reviewId, managerNote);
            TempData["SuccessMessage"] = "Review report acknowledged and updated successfully.";

            return RedirectToAction("ManagerReports");
        }
    }
}
