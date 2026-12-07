using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using edu_manage.Data;
using edu_manage.Models;

namespace edu_manage.Controllers
{
    [Authorize] // Requires login
    public class CompanyController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CompanyController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<bool> CanManageAsync(ApplicationUser? user)
        {
            if (user == null) return false;
            return await _userManager.IsInRoleAsync(user, "Manager") || await _userManager.IsInRoleAsync(user, "Admin");
        }

        // Helper: build a list of UserDisplayItems for a company
        private async Task<List<UserDisplayItem>> BuildUserListAsync(Company company)
        {
            var list = new List<UserDisplayItem>();
            foreach (var user in company.Users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                list.Add(new UserDisplayItem
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? "",
                    Role = roles.FirstOrDefault() ?? "Student",
                    CompanyName = company.CompanyName
                });
            }
            return list;
        }

        // GET: /Company/Dashboard (Company role only)
        [HttpGet]
        [Authorize(Roles = "Company")]
        public async Task<IActionResult> Dashboard()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || currentUser.CompanyId == null)
                return RedirectToAction("AccessDenied", "Account");

            var company = await _context.Companies
                .Include(c => c.Users)
                .FirstOrDefaultAsync(c => c.CompanyId == currentUser.CompanyId);

            if (company == null)
                return NotFound();

            var userList = await BuildUserListAsync(company);
            ViewBag.EnrolledUsers = userList;
            ViewBag.TotalStudents = userList.Count(u => u.Role == "Student");
            ViewBag.TotalTeachers = userList.Count(u => u.Role == "Teacher");

            return View(company);
        }

        // GET: /Company/Create (Manager & Admin)
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (!await CanManageAsync(currentUser))
                return RedirectToAction("AccessDenied", "Account");

            return View(new Company { IsActive = true });
        }

        // POST: /Company/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Company company)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (!await CanManageAsync(currentUser))
                return RedirectToAction("AccessDenied", "Account");

            if (!string.IsNullOrEmpty(company.Email) && await _context.Companies.AnyAsync(c => c.Email == company.Email))
                ModelState.AddModelError("Email", "A company/institute with this official email address already exists.");

            if (!string.IsNullOrEmpty(company.Phone) && await _context.Companies.AnyAsync(c => c.Phone == company.Phone))
                ModelState.AddModelError("Phone", "A company/institute with this phone number already exists.");

            if (ModelState.IsValid)
            {
                _context.Companies.Add(company);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Company/Institute '{company.CompanyName}' successfully added!";
                return RedirectToAction("Details", new { id = company.CompanyId });
            }

            return View(company);
        }

        // GET: /Company/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var company = await _context.Companies
                .Include(c => c.Users)
                .FirstOrDefaultAsync(c => c.CompanyId == id);

            if (company == null)
                return NotFound();

            var userList = await BuildUserListAsync(company);
            ViewBag.EnrolledUsers = userList;
            ViewBag.TotalStudents = userList.Count(u => u.Role == "Student");
            ViewBag.TotalTeachers = userList.Count(u => u.Role == "Teacher");

            return View(company);
        }

        // GET: /Company/Edit/5 (Manager & Admin)
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (!await CanManageAsync(currentUser))
                return RedirectToAction("AccessDenied", "Account");

            var company = await _context.Companies.FindAsync(id);
            if (company == null)
                return NotFound();

            return View(company);
        }

        // POST: /Company/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Company company)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (!await CanManageAsync(currentUser))
                return RedirectToAction("AccessDenied", "Account");

            if (id != company.CompanyId)
                return NotFound();

            if (!string.IsNullOrEmpty(company.Email) && await _context.Companies.AnyAsync(c => c.CompanyId != company.CompanyId && c.Email == company.Email))
                ModelState.AddModelError("Email", "Another company/institute is already using this official email address.");

            if (!string.IsNullOrEmpty(company.Phone) && await _context.Companies.AnyAsync(c => c.CompanyId != company.CompanyId && c.Phone == company.Phone))
                ModelState.AddModelError("Phone", "Another company/institute is already using this phone number.");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(company);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Company '{company.CompanyName}' updated successfully!";
                    return RedirectToAction("Details", new { id = company.CompanyId });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Companies.AnyAsync(e => e.CompanyId == company.CompanyId))
                        return NotFound();
                    throw;
                }
            }

            return View(company);
        }

        // POST: /Company/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (!await CanManageAsync(currentUser))
                return RedirectToAction("AccessDenied", "Account");

            var company = await _context.Companies.FindAsync(id);
            if (company == null)
                return NotFound();

            company.IsActive = !company.IsActive;
            await _context.SaveChangesAsync();

            var statusDesc = company.IsActive ? "ACTIVATED" : "DEACTIVATED / BANNED (New admissions blocked)";
            TempData["SuccessMessage"] = $"Institute '{company.CompanyName}' status has been set to: {statusDesc}!";

            return RedirectToAction("Details", new { id = company.CompanyId });
        }
    }
}
