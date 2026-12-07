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
    public class FeePaymentService
    {
        private readonly string _filePath;
        private static readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

        public FeePaymentService(IWebHostEnvironment env)
        {
            var dataDir = Path.Combine(env.ContentRootPath, "Data");
            Directory.CreateDirectory(dataDir);
            _filePath = Path.Combine(dataDir, "fee_payments.json");
        }

        // ── Internal helpers ───────────────────────────────────────────────
        private async Task<List<FeePayment>> ReadAsync()
        {
            if (!File.Exists(_filePath))
            {
                var seedData = GetDefaultSeedPayments();
                var jsonSeed = JsonSerializer.Serialize(seedData, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(_filePath, jsonSeed);
                return seedData;
            }

            try
            {
                var json = await File.ReadAllTextAsync(_filePath);
                return JsonSerializer.Deserialize<List<FeePayment>>(json) ?? new List<FeePayment>();
            }
            catch
            {
                return new List<FeePayment>();
            }
        }

        private async Task WriteAsync(List<FeePayment> data)
        {
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_filePath, json);
        }

        private List<FeePayment> GetDefaultSeedPayments()
        {
            return new List<FeePayment>
            {
                new FeePayment
                {
                    Id = Guid.NewGuid().ToString(),
                    StudentId = "sample-student-1",
                    StudentName = "Sadia Karim",
                    StudentEmail = "sadia.student@gmail.com",
                    CompanyId = 1,
                    CompanyName = "EduManage Coaching Institute",
                    PaymentMonth = "October 2026",
                    Amount = 1500,
                    PaymentMethod = "bKash",
                    TransactionId = "TRX-BKASH-892104",
                    PaidAt = DateTime.UtcNow.AddDays(-28),
                    IsVerified = true,
                    ManagerNote = "Verified via bKash merchant statement."
                },
                new FeePayment
                {
                    Id = Guid.NewGuid().ToString(),
                    StudentId = "sample-student-1",
                    StudentName = "Sadia Karim",
                    StudentEmail = "sadia.student@gmail.com",
                    CompanyId = 1,
                    CompanyName = "EduManage Coaching Institute",
                    PaymentMonth = "November 2026",
                    Amount = 1500,
                    PaymentMethod = "bKash",
                    TransactionId = "TRX-BKASH-932145",
                    PaidAt = DateTime.UtcNow.AddDays(-5),
                    IsVerified = true,
                    ManagerNote = "Verified."
                },
                new FeePayment
                {
                    Id = Guid.NewGuid().ToString(),
                    StudentId = "sample-student-2",
                    StudentName = "Tanvir Hossain",
                    StudentEmail = "tanvir.student@gmail.com",
                    CompanyId = 1,
                    CompanyName = "EduManage Coaching Institute",
                    PaymentMonth = "September 2026",
                    Amount = 1500,
                    PaymentMethod = "Nagad",
                    TransactionId = "TRX-NAGAD-554123",
                    PaidAt = DateTime.UtcNow.AddDays(-60),
                    IsVerified = true,
                    ManagerNote = "Verified."
                }
            };
        }

        // ── Public API ─────────────────────────────────────────────────────

        private static bool MatchStudent(FeePayment p, string studentId, string? studentEmail)
        {
            if (!string.IsNullOrEmpty(studentId) && p.StudentId.Equals(studentId, StringComparison.OrdinalIgnoreCase)) return true;
            if (!string.IsNullOrEmpty(studentEmail) && !string.IsNullOrEmpty(p.StudentEmail) && p.StudentEmail.Equals(studentEmail, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public async Task<List<FeePayment>> GetStudentPaymentsAsync(string studentId, string? studentEmail = null)
        {
            var all = await ReadAsync();
            return all.Where(p => MatchStudent(p, studentId, studentEmail))
                      .OrderByDescending(p => p.PaidAt)
                      .ToList();
        }

        public async Task<List<FeePayment>> GetBranchPaymentsAsync(int companyId)
        {
            var all = await ReadAsync();
            return all.Where(p => p.CompanyId == companyId)
                      .OrderByDescending(p => p.PaidAt)
                      .ToList();
        }

        public async Task<List<FeePayment>> GetAllPaymentsAsync()
        {
            var all = await ReadAsync();
            return all.OrderByDescending(p => p.PaidAt).ToList();
        }

        public async Task<FeePayment?> GetPaymentForMonthAsync(string studentId, string month, string? studentEmail = null)
        {
            var all = await ReadAsync();
            return all.FirstOrDefault(p =>
                MatchStudent(p, studentId, studentEmail) &&
                p.PaymentMonth.Equals(month, StringComparison.OrdinalIgnoreCase));
        }

        public async Task AddPaymentAsync(FeePayment payment)
        {
            await _lock.WaitAsync();
            try
            {
                var all = await ReadAsync();
                all.Add(payment);
                await WriteAsync(all);
            }
            finally { _lock.Release(); }
        }

        public async Task VerifyPaymentAsync(string paymentId, string note)
        {
            await _lock.WaitAsync();
            try
            {
                var all = await ReadAsync();
                var p = all.FirstOrDefault(x => x.Id == paymentId);
                if (p != null)
                {
                    p.IsVerified = true;
                    p.ManagerNote = note;
                }
                await WriteAsync(all);
            }
            finally { _lock.Release(); }
        }

        /// <summary>
        /// Returns the list of months that are unpaid (e.g. October 2026, November 2026).
        /// </summary>
        public async Task<List<string>> GetUnpaidMonthsAsync(string studentId, DateTime now, string? studentEmail = null)
        {
            var all = await ReadAsync();
            var paid = all
                .Where(p => MatchStudent(p, studentId, studentEmail))
                .Select(p => p.PaymentMonth)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var unpaid = new List<string>();

            // We check past 1 month and current month (total 2 billing months)
            var prevMonth = now.AddMonths(-1).ToString("MMMM yyyy");
            var curMonth = now.ToString("MMMM yyyy");

            if (!paid.Contains(prevMonth)) unpaid.Add(prevMonth);
            if (!paid.Contains(curMonth)) unpaid.Add(curMonth);

            return unpaid;
        }

        /// <summary>
        /// Returns overdue months that are in the past (> 30 days / prior billing cycles).
        /// </summary>
        public async Task<List<string>> GetOverdueMonthsAsync(string studentId, DateTime now, string? studentEmail = null)
        {
            var all = await ReadAsync();
            var paid = all
                .Where(p => MatchStudent(p, studentId, studentEmail))
                .Select(p => p.PaymentMonth)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var overdue = new List<string>();
            var prevMonth = now.AddMonths(-1).ToString("MMMM yyyy");
            if (!paid.Contains(prevMonth))
            {
                overdue.Add(prevMonth);
            }

            return overdue;
        }

        /// <summary>
        /// Returns true if student has unpaid fees for more than 1 month (> 1 month overdue).
        /// Specifically: if total unpaid months > 1 (e.g. October 2026 AND November 2026 unpaid).
        /// </summary>
        public async Task<bool> IsPortalBlockedAsync(string studentId, DateTime now, string? studentEmail = null)
        {
            var unpaid = await GetUnpaidMonthsAsync(studentId, now, studentEmail);
            return unpaid.Count > 1;
        }

        /// <summary>
        /// Returns count of total unpaid months.
        /// </summary>
        public async Task<int> UnpaidMonthsCountAsync(string studentId, DateTime now, string? studentEmail = null)
        {
            var unpaid = await GetUnpaidMonthsAsync(studentId, now, studentEmail);
            return unpaid.Count;
        }

        /// <summary>
        /// Quick simulation helper so testing blocked/unblocked states is effortless.
        /// </summary>
        public async Task SetStudentScenarioAsync(string studentId, string studentName, string studentEmail, int companyId, string scenario)
        {
            await _lock.WaitAsync();
            try
            {
                var all = await ReadAsync();
                all.RemoveAll(p => MatchStudent(p, studentId, studentEmail));

                var now = DateTime.Now;
                var prevMonth = now.AddMonths(-1).ToString("MMMM yyyy");
                var curMonth = now.ToString("MMMM yyyy");

                if (scenario == "Clear")
                {
                    // Paid both October and November
                    all.Add(new FeePayment
                    {
                        StudentId = studentId,
                        StudentName = studentName,
                        StudentEmail = studentEmail,
                        CompanyId = companyId,
                        CompanyName = "EduManage Coaching Institute",
                        PaymentMonth = prevMonth,
                        Amount = 1500,
                        PaymentMethod = "bKash",
                        TransactionId = "TRX-CLR-PREV",
                        PaidAt = DateTime.UtcNow.AddDays(-20),
                        IsVerified = true,
                        ManagerNote = "Verified."
                    });
                    all.Add(new FeePayment
                    {
                        StudentId = studentId,
                        StudentName = studentName,
                        StudentEmail = studentEmail,
                        CompanyId = companyId,
                        CompanyName = "EduManage Coaching Institute",
                        PaymentMonth = curMonth,
                        Amount = 1500,
                        PaymentMethod = "bKash",
                        TransactionId = "TRX-CLR-CURR",
                        PaidAt = DateTime.UtcNow.AddDays(-2),
                        IsVerified = true,
                        ManagerNote = "Verified."
                    });
                }
                else if (scenario == "Due1Month")
                {
                    // Paid previous month (October), but current month (November) is due
                    // Result: 1 month due, NOT blocked (Warning reminder only)
                    all.Add(new FeePayment
                    {
                        StudentId = studentId,
                        StudentName = studentName,
                        StudentEmail = studentEmail,
                        CompanyId = companyId,
                        CompanyName = "EduManage Coaching Institute",
                        PaymentMonth = prevMonth,
                        Amount = 1500,
                        PaymentMethod = "bKash",
                        TransactionId = "TRX-DUE1-OK",
                        PaidAt = DateTime.UtcNow.AddDays(-20),
                        IsVerified = true,
                        ManagerNote = "Verified."
                    });
                }
                else if (scenario == "OverdueBlocked")
                {
                    // Both previous month and current month are unpaid!
                    // Result: 2 months unpaid (> 1 month due) -> PORTAL BLOCKED!
                    // No records added.
                }

                await WriteAsync(all);
            }
            finally { _lock.Release(); }
        }
    }
}
