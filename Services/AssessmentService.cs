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
    public class AssessmentService
    {
        private readonly string _filePath;
        private static readonly object _lock = new();

        public AssessmentService(IWebHostEnvironment env)
        {
            var dataDir = Path.Combine(env.ContentRootPath, "Data");
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }
            _filePath = Path.Combine(dataDir, "assessments.json");
            EnsureInitialData();
        }

        private void EnsureInitialData()
        {
            lock (_lock)
            {
                if (!File.Exists(_filePath))
                {
                    var initialAssessments = new List<MonthlyAssessment>
                    {
                        new MonthlyAssessment
                        {
                            Id = Guid.NewGuid().ToString(),
                            MonthYear = "November 2026",
                            CompanyId = 1,
                            CompanyName = "EduManage Coaching Institute",
                            CompanyRating = 4.9,
                            CompanyRemarks = "Based on student reviews and administrative audits, this branch maintained a 96% attendance record, top-tier mock test results, and superior classroom discipline.",
                            TeacherName = "Prof. Rafiqul Islam",
                            Subject = "Higher Mathematics & Calculus",
                            TeacherRating = 4.95,
                            TeacherRemarks = "Rated best teacher by 98% of students this month for exceptional conceptual clarity in Calculus and friendly problem-solving sessions.",
                            CreatedAt = DateTime.UtcNow
                        }
                    };

                    var json = JsonSerializer.Serialize(initialAssessments, new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(_filePath, json);
                }
            }
        }

        public async Task<List<MonthlyAssessment>> GetAllAssessmentsAsync()
        {
            if (!File.Exists(_filePath))
            {
                return new List<MonthlyAssessment>();
            }

            var json = await File.ReadAllTextAsync(_filePath);
            return JsonSerializer.Deserialize<List<MonthlyAssessment>>(json) ?? new List<MonthlyAssessment>();
        }

        public async Task<MonthlyAssessment?> GetLatestAssessmentAsync()
        {
            var list = await GetAllAssessmentsAsync();
            return list.OrderByDescending(a => a.CreatedAt).FirstOrDefault();
        }

        public async Task AddAssessmentAsync(MonthlyAssessment assessment)
        {
            var list = await GetAllAssessmentsAsync();
            list.Insert(0, assessment);

            var json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_filePath, json);
        }
    }
}
