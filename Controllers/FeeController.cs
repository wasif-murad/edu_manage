using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using edu_manage.Data;
using edu_manage.Models;
using edu_manage.Services;

namespace edu_manage.Controllers
{
    [Authorize]
    public class FeeController : Controller
    {
        private readonly FeePaymentService _feeService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public FeeController(
            FeePaymentService feeService,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _feeService = feeService;
            _userManager = userManager;
            _context = context;
        }

        // ================================================================
        // 1. STUDENT: Pay Monthly Fee (GET)
        // ================================================================
        [Authorize(Roles = "Student")]
        [HttpGet]
        public async Task<IActionResult> Pay(string? month)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var now = DateTime.Now;
            var currentMonth = now.ToString("MMMM yyyy");
            var previousMonth = now.AddMonths(-1).ToString("MMMM yyyy");

            var unpaidMonths = await _feeService.GetUnpaidMonthsAsync(user.Id, now);
            var overdueMonths = await _feeService.GetOverdueMonthsAsync(user.Id, now);
            bool isBlocked = await _feeService.IsPortalBlockedAsync(user.Id, now);
            int unpaidCount = unpaidMonths.Count;

            // Default target month to pay
            string targetMonth = !string.IsNullOrEmpty(month)
                ? month
                : (unpaidMonths.FirstOrDefault() ?? currentMonth);

            var alreadyPaidTarget = await _feeService.GetPaymentForMonthAsync(user.Id, targetMonth);
            var history = await _feeService.GetStudentPaymentsAsync(user.Id);

            string companyName = "EduManage Coaching Institute";
            if (user.CompanyId.HasValue)
            {
                var co = await _context.Companies.FindAsync(user.CompanyId.Value);
                if (co != null) companyName = co.CompanyName;
            }

            ViewBag.CurrentMonth = currentMonth;
            ViewBag.PreviousMonth = previousMonth;
            ViewBag.SelectedMonth = targetMonth;
            ViewBag.UnpaidMonths = unpaidMonths;
            ViewBag.OverdueMonths = overdueMonths;
            ViewBag.AlreadyPaid = alreadyPaidTarget;
            ViewBag.IsBlocked = isBlocked;
            ViewBag.UnpaidCount = unpaidCount;
            ViewBag.PaymentHistory = history;
            ViewBag.CompanyName = companyName;
            ViewBag.StudentName = user.FullName;

            var model = new FeePayment
            {
                StudentId = user.Id,
                StudentName = user.FullName,
                StudentEmail = user.Email ?? "",
                CompanyId = user.CompanyId ?? 1,
                CompanyName = companyName,
                PaymentMonth = targetMonth,
                Amount = 1500
            };

            return View(model);
        }

        // ================================================================
        // 2. STUDENT: Pay Monthly Fee (POST)
        // ================================================================
        [Authorize(Roles = "Student")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(FeePayment model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var now = DateTime.Now;
            var currentMonth = now.ToString("MMMM yyyy");

            // Prevent duplicate payment for same month
            var existing = await _feeService.GetPaymentForMonthAsync(user.Id, model.PaymentMonth);
            if (existing != null)
            {
                TempData["ErrorMessage"] = $"You have already paid the fee for {model.PaymentMonth}.";
                return RedirectToAction("Pay");
            }

            if (string.IsNullOrWhiteSpace(model.TransactionId))
            {
                TempData["ErrorMessage"] = "Please enter a valid Transaction ID / Reference Number.";
                return RedirectToAction("Pay");
            }

            // Fill in server-side fields
            model.Id = Guid.NewGuid().ToString();
            model.StudentId = user.Id;
            model.StudentName = user.FullName;
            model.StudentEmail = user.Email ?? "";
            model.CompanyId = user.CompanyId ?? 1;
            model.PaidAt = DateTime.UtcNow;
            model.IsVerified = false;

            if (user.CompanyId.HasValue)
            {
                var co = await _context.Companies.FindAsync(user.CompanyId.Value);
                if (co != null) model.CompanyName = co.CompanyName;
            }

            await _feeService.AddPaymentAsync(model);

            TempData["SuccessMessage"] = $"✅ Fee payment of ৳{model.Amount:N0} for {model.PaymentMonth} submitted successfully via {model.PaymentMethod}! Your Branch Manager will verify the transaction shortly.";
            return RedirectToAction("Dashboard", "Home");
        }

        // ================================================================
        // 3. MANAGER / ADMIN: View & verify fee payments
        // ================================================================
        [Authorize(Roles = "Manager,Admin")]
        [HttpGet]
        public async Task<IActionResult> Payments(string? month)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            bool isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

            System.Collections.Generic.List<FeePayment> payments;
            if (isAdmin)
                payments = await _feeService.GetAllPaymentsAsync();
            else
                payments = await _feeService.GetBranchPaymentsAsync(user.CompanyId ?? 1);

            if (!string.IsNullOrEmpty(month) && month != "All")
                payments = payments.FindAll(p => p.PaymentMonth.Equals(month, StringComparison.OrdinalIgnoreCase));

            ViewBag.CurrentMonthFilter = month ?? "All";
            ViewBag.IsAdmin = isAdmin;
            ViewBag.TotalPayments = payments.Count;
            ViewBag.TotalAmount = 0m;
            foreach (var p in payments) ViewBag.TotalAmount += p.Amount;
            ViewBag.PendingVerification = payments.FindAll(p => !p.IsVerified).Count;

            return View(payments);
        }

        // ================================================================
        // 4. MANAGER / ADMIN: Verify a payment
        // ================================================================
        [Authorize(Roles = "Manager,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verify(string paymentId, string managerNote)
        {
            if (string.IsNullOrWhiteSpace(managerNote))
                managerNote = "Payment verified by Branch Management.";

            await _feeService.VerifyPaymentAsync(paymentId, managerNote);
            TempData["SuccessMessage"] = "Payment verified successfully.";
            return RedirectToAction("Payments");
        }
    }
}
