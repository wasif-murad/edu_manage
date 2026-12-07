using edu_manage.Data;
using edu_manage.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace edu_manage.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            ApplicationDbContext context)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Dashboard", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user != null)
                {
                    var result = await _signInManager.PasswordSignInAsync(
                        user.UserName!,
                        model.Password,
                        model.RememberMe,
                        lockoutOnFailure: false);

                    if (result.Succeeded)
                    {
                        var assignedRoles = await _userManager.GetRolesAsync(user);
                        var selectedPortal = string.IsNullOrWhiteSpace(model.PortalRole) ? "User" : model.PortalRole;
                        var portalMatches = selectedPortal switch
                        {
                            "Admin" => assignedRoles.Contains("Admin"),
                            "Manager" => assignedRoles.Contains("Manager"),
                            "User" => assignedRoles.Contains("Student") || assignedRoles.Contains("Teacher"),
                            _ => false
                        };

                        if (!portalMatches)
                        {
                            await _signInManager.SignOutAsync();
                            ModelState.AddModelError(string.Empty, "This account does not have access to the selected portal. Please choose the correct portal.");
                            return View(model);
                        }

                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        {
                            return Redirect(returnUrl);
                        }
                        return RedirectToAction("Dashboard", "Home");
                    }
                }

                ModelState.AddModelError(string.Empty, "Invalid login credentials. Please check your email and password.");
            }

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Register(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Dashboard", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            await PopulateDropdownsAsync();

            var defaultCompany = await _context.Companies.FirstOrDefaultAsync(c => c.IsActive);
            var model = new RegisterViewModel
            {
                CompanyId = defaultCompany?.CompanyId ?? 1,
                Role = "Student"
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            // Security Check: Public registration cannot create Admin or Manager accounts
            if (string.Equals(model.Role, "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(model.Role, "Manager", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("Role", "Admin and Manager roles can only be appointed by System Administrators. Only Student and Teacher accounts can be registered publicly.");
            }

            if (ModelState.IsValid)
            {
                var existingEmail = await _userManager.FindByEmailAsync(model.Email);
                if (existingEmail != null)
                {
                    ModelState.AddModelError("Email", "An account with this email address already exists.");
                }

                var existingPhone = await _userManager.Users.AnyAsync(u => u.PhoneNumber == model.PhoneNumber);
                if (existingPhone)
                {
                    ModelState.AddModelError("PhoneNumber", "An account with this mobile phone number already exists.");
                }

                if (existingEmail == null && !existingPhone)
                {
                    var user = new ApplicationUser
                    {
                        UserName = model.Email,
                        Email = model.Email,
                        PhoneNumber = model.PhoneNumber,
                        FullName = model.FullName,
                        CompanyId = model.CompanyId,
                        EmailConfirmed = true
                    };

                    var result = await _userManager.CreateAsync(user, model.Password);
                    if (result.Succeeded)
                    {
                        // Ensure role exists and assign
                        if (!string.IsNullOrEmpty(model.Role))
                        {
                            if (!await _roleManager.RoleExistsAsync(model.Role))
                            {
                                await _roleManager.CreateAsync(new ApplicationRole
                                {
                                    Name = model.Role,
                                    Description = model.Role + " Role"
                                });
                            }
                            await _userManager.AddToRoleAsync(user, model.Role);
                        }

                        // Auto sign in the newly registered user
                        await _signInManager.SignInAsync(user, isPersistent: false);

                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        {
                            return Redirect(returnUrl);
                        }
                        return RedirectToAction("Dashboard", "Home");
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }

            await PopulateDropdownsAsync();
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    ModelState.AddModelError("Email", "No account registered with this email address was found.");
                    return View(model);
                }

                // Generate secure password reset token
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                ViewBag.ResetToken = token;
                ViewBag.UserEmail = user.Email;
                ViewBag.DirectResetUrl = Url.Action("ResetPassword", "Account", new { email = user.Email, token = token });

                return View("ForgotPasswordConfirmation");
            }
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string? token = null, string? email = null)
        {
            var model = new ResetPasswordViewModel
            {
                Token = token ?? "",
                Email = email ?? ""
            };
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "No account was found associated with this email address.");
                return View(model);
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Your password has been successfully reset! Please sign in with your new password.";
                return RedirectToAction("Login", "Account");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: /Account/AppointManager (Admin only)
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AppointManager()
        {
            var model = new AppointManagerViewModel();
            await PopulateManagerDropdownsAsync(model);
            return View(model);
        }

        // POST: /Account/AppointManager
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AppointManager(AppointManagerViewModel model)
        {
            if (ModelState.IsValid)
            {
                var targetEmail = model.Email.Trim();
                var existingUser = await _userManager.FindByEmailAsync(targetEmail);

                if (existingUser != null)
                {
                    // Existing User: Elevate to Manager
                    var existingRoles = await _userManager.GetRolesAsync(existingUser);
                    if (existingRoles.Contains("Admin"))
                    {
                        ModelState.AddModelError("Email", "This user is already a System Administrator and cannot be demoted.");
                        await PopulateManagerDropdownsAsync(model);
                        return View(model);
                    }

                    // Update assigned branch & details
                    existingUser.CompanyId = model.CompanyId;
                    if (!string.IsNullOrWhiteSpace(model.FullName))
                    {
                        existingUser.FullName = model.FullName;
                    }
                    if (!string.IsNullOrWhiteSpace(model.PhoneNumber))
                    {
                        existingUser.PhoneNumber = model.PhoneNumber;
                    }

                    // Remove existing role (e.g. Student or Teacher) and grant Manager
                    await _userManager.RemoveFromRolesAsync(existingUser, existingRoles);
                    await _userManager.AddToRoleAsync(existingUser, "Manager");
                    await _userManager.UpdateAsync(existingUser);

                    TempData["SuccessMessage"] = $"User '{existingUser.FullName}' ({existingUser.Email}) has been successfully appointed as Branch Manager!";
                    return RedirectToAction("AppointManager");
                }
                else
                {
                    // New User: Create account and assign Manager
                    var newUser = new ApplicationUser
                    {
                        UserName = targetEmail,
                        Email = targetEmail,
                        FullName = string.IsNullOrWhiteSpace(model.FullName) ? "Branch Manager" : model.FullName,
                        PhoneNumber = model.PhoneNumber ?? "",
                        CompanyId = model.CompanyId,
                        EmailConfirmed = true
                    };

                    var pwd = string.IsNullOrWhiteSpace(model.TemporaryPassword) ? "Manager@123" : model.TemporaryPassword;
                    var result = await _userManager.CreateAsync(newUser, pwd);

                    if (result.Succeeded)
                    {
                        await _userManager.AddToRoleAsync(newUser, "Manager");
                        TempData["SuccessMessage"] = $"New Manager account for '{newUser.Email}' created with password '{pwd}' and granted Manager access!";
                        return RedirectToAction("AppointManager");
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }

            await PopulateManagerDropdownsAsync(model);
            return View(model);
        }

        private async Task PopulateManagerDropdownsAsync(AppointManagerViewModel model)
        {
            var companies = await _context.Companies
                .Where(c => c.IsActive)
                .OrderBy(c => c.CompanyName)
                .ToListAsync();

            ViewBag.Companies = new SelectList(companies, "CompanyId", "CompanyName", model.CompanyId);

            // Fetch current managers
            var managerUsers = await _userManager.GetUsersInRoleAsync("Manager");
            model.CurrentManagers = new List<UserDisplayItem>();

            foreach (var u in managerUsers)
            {
                var company = u.CompanyId.HasValue ? await _context.Companies.FindAsync(u.CompanyId.Value) : null;
                model.CurrentManagers.Add(new UserDisplayItem
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email ?? "",
                    Role = "Manager",
                    CompanyName = company?.CompanyName ?? "Unassigned"
                });
            }
        }

        private async Task PopulateDropdownsAsync()
        {
            var companies = await _context.Companies
                .Where(c => c.IsActive)
                .OrderBy(c => c.CompanyName)
                .ToListAsync();

            ViewBag.Companies = new SelectList(companies, "CompanyId", "CompanyName");

            // Exclude Admin & Manager: Only Student and Teacher roles can be registered by the public
            var roles = await _roleManager.Roles
                .Where(r => r.Name != "Admin" && r.Name != "Manager")
                .OrderBy(r => r.Name)
                .Select(r => r.Name)
                .ToListAsync();

            // Default roles if empty
            if (roles.Count == 0)
            {
                roles = new List<string?> { "Student", "Teacher" };
            }

            ViewBag.Roles = new SelectList(roles);
        }
    }
}
