using System;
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
    [Authorize] // Requires login
    public class AssessmentController : Controller
    {
        private readonly AssessmentService _assessmentService;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AssessmentController(
            AssessmentService assessmentService,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _assessmentService = assessmentService;
            _context = context;
            _userManager = userManager;
        }

        private async Task<bool> CanManageAsync(ApplicationUser? user)
        {
            if (user == null) return false;
            return await _userManager.IsInRoleAsync(user, "Manager") || await _userManager.IsInRoleAsync(user, "Admin");
        }

        // GET: /Assessment
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var assessments = await _assessmentService.GetAllAssessmentsAsync();
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = currentUser != null && await _userManager.IsInRoleAsync(currentUser, "Admin");
            var isManager = currentUser != null && await _userManager.IsInRoleAsync(currentUser, "Manager");
            ViewBag.IsAdmin = isAdmin;
            ViewBag.IsManager = isManager;
            ViewBag.CanManage = isAdmin || isManager;

            return View(assessments);
        }

        // GET: /Assessment/Evaluate (Manager & Admin)
        [HttpGet]
        public async Task<IActionResult> Evaluate()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (!await CanManageAsync(currentUser))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var companies = await _context.Companies
                .Where(c => c.IsActive)
                .OrderBy(c => c.CompanyName)
                .ToListAsync();

            ViewBag.Companies = new SelectList(companies, "CompanyId", "CompanyName");

            var model = new MonthlyAssessment
            {
                MonthYear = DateTime.Now.ToString("MMMM yyyy"),
                CompanyRating = 4.9,
                TeacherRating = 4.95
            };

            return View(model);
        }

        // POST: /Assessment/Evaluate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Evaluate(MonthlyAssessment model)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (!await CanManageAsync(currentUser))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (ModelState.IsValid)
            {
                var company = await _context.Companies.FindAsync(model.CompanyId);
                if (company != null)
                {
                    model.CompanyName = company.CompanyName;
                }

                await _assessmentService.AddAssessmentAsync(model);
                TempData["SuccessMessage"] = $"Monthly Assessment for '{model.MonthYear}' has been successfully published!";
                return RedirectToAction("Index");
            }

            var companies = await _context.Companies
                .Where(c => c.IsActive)
                .OrderBy(c => c.CompanyName)
                .ToListAsync();

            ViewBag.Companies = new SelectList(companies, "CompanyId", "CompanyName", model.CompanyId);
            return View(model);
        }
    }
}
