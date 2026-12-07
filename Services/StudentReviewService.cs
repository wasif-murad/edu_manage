using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using edu_manage.Models;
using Microsoft.AspNetCore.Hosting;

namespace edu_manage.Services
{
    public class StudentReviewService
    {
        private readonly string _filePath;
        private static readonly object _lock = new();

        public StudentReviewService(IWebHostEnvironment env)
        {
            var dataDir = Path.Combine(env.ContentRootPath, "Data");
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }
            _filePath = Path.Combine(dataDir, "student_reviews.json");
            EnsureInitialData();
        }

        private void EnsureInitialData()
        {
            lock (_lock)
            {
                if (!File.Exists(_filePath))
                {
                    var initialReviews = new List<StudentMonthlyReview>
                    {
                        new StudentMonthlyReview
                        {
                            Id = Guid.NewGuid().ToString(),
                            StudentId = "sample-student-1",
                            StudentName = "Sadia Karim",
                            StudentEmail = "sadia.student@gmail.com",
                            CompanyId = 1,
                            CompanyName = "EduManage Coaching Institute",
                            ReviewMonth = "November 2026",
                            CoachingRating = 5,
                            EnvironmentRating = 5,
                            ExamQualityRating = 5,
                            CoachingFeedback = "The library facilities and air-conditioned study rooms have been wonderful this month. Weekly model test answer scripts were returned within 2 days with constructive corrections.",
                            TeacherName = "Prof. Rafiqul Islam",
                            Subject = "Higher Mathematics",
                            TeacherClarityRating = 5,
                            TeacherSupportRating = 5,
                            TeacherOverallRating = 5,
                            TeacherFeedback = "Sir explained the Calculus integration tricks with absolute clarity. The extra 30 minutes doubt-clearing session after class helped me clear all my previous confusion.",
                            CreatedAt = DateTime.UtcNow.AddDays(-3),
                            IsViewedByManager = true,
                            ManagerNote = "Acknowledged. Great feedback for Prof. Rafiqul. We will ensure the library study hours remain extended until 9:00 PM.",
                            ManagerViewedAt = DateTime.UtcNow.AddDays(-2)
                        },
                        new StudentMonthlyReview
                        {
                            Id = Guid.NewGuid().ToString(),
                            StudentId = "sample-student-2",
                            StudentName = "Tanvir Hossain",
                            StudentEmail = "tanvir.student@gmail.com",
                            CompanyId = 1,
                            CompanyName = "EduManage Coaching Institute",
                            ReviewMonth = "November 2026",
                            CoachingRating = 4,
                            EnvironmentRating = 4,
                            ExamQualityRating = 5,
                            CoachingFeedback = "Model tests are standard and closely simulate actual BUET & Medical entrance examination question formats. Would appreciate a few more drinking water dispensers on the 3rd floor.",
                            TeacherName = "Dr. Nusrat Jahan",
                            Subject = "Physics",
                            TeacherClarityRating = 5,
                            TeacherSupportRating = 5,
                            TeacherOverallRating = 5,
                            TeacherFeedback = "Dr. Nusrat explains modern physics with real-life practical examples. Her slide notes and formula cheat-sheets are exceptionally helpful for quick revision.",
                            CreatedAt = DateTime.UtcNow.AddDays(-1),
                            IsViewedByManager = false,
                            ManagerNote = null
                        }
                    };

                    var json = JsonSerializer.Serialize(initialReviews, new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(_filePath, json);
                }
            }
        }

        public async Task<List<StudentMonthlyReview>> GetAllReviewsAsync()
        {
            if (!File.Exists(_filePath))
            {
                return new List<StudentMonthlyReview>();
            }

            var json = await File.ReadAllTextAsync(_filePath);
            return JsonSerializer.Deserialize<List<StudentMonthlyReview>>(json) ?? new List<StudentMonthlyReview>();
        }

        public async Task<List<StudentMonthlyReview>> GetReviewsByCompanyAsync(int companyId)
        {
            var all = await GetAllReviewsAsync();
            return all.Where(r => r.CompanyId == companyId).OrderByDescending(r => r.CreatedAt).ToList();
        }

        public async Task<List<StudentMonthlyReview>> GetReviewsByStudentAsync(string studentId)
        {
            var all = await GetAllReviewsAsync();
            return all.Where(r => r.StudentId == studentId).OrderByDescending(r => r.CreatedAt).ToList();
        }

        public async Task<bool> HasStudentReviewedAsync(string studentId, string reviewMonth)
        {
            var all = await GetAllReviewsAsync();
            return all.Any(r => r.StudentId == studentId && r.ReviewMonth.Equals(reviewMonth, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<StudentMonthlyReview?> GetStudentReviewForMonthAsync(string studentId, string reviewMonth)
        {
            var all = await GetAllReviewsAsync();
            return all.FirstOrDefault(r => r.StudentId == studentId && r.ReviewMonth.Equals(reviewMonth, StringComparison.OrdinalIgnoreCase));
        }

        public async Task AddReviewAsync(StudentMonthlyReview review)
        {
            var list = await GetAllReviewsAsync();
            list.Insert(0, review);

            var json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_filePath, json);
        }

        public async Task<bool> AcknowledgeReviewAsync(string reviewId, string managerNote)
        {
            var list = await GetAllReviewsAsync();
            var target = list.FirstOrDefault(r => r.Id == reviewId);
            if (target != null)
            {
                target.IsViewedByManager = true;
                target.ManagerNote = managerNote;
                target.ManagerViewedAt = DateTime.UtcNow;

                var json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(_filePath, json);
                return true;
            }
            return false;
        }

        public async Task<StudentMonthlyReview?> GetReviewByIdAsync(string id)
        {
            var list = await GetAllReviewsAsync();
            return list.FirstOrDefault(r => r.Id == id);
        }
    }
}
