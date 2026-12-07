using edu_manage.Data;
using edu_manage.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace edu_manage.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessageController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // POST: Student sends a new message to manager
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Send(string body)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || user.CompanyId == null)
                return RedirectToAction("Dashboard", "Home");

            if (!string.IsNullOrWhiteSpace(body))
            {
                _context.StudentMessages.Add(new StudentMessage
                {
                    SenderId = user.Id,
                    SenderName = user.FullName,
                    SenderRole = "Student",
                    CompanyId = user.CompanyId.Value,
                    Body = body.Trim(),
                    SentAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
                TempData["MsgSuccess"] = "Your message has been sent to the manager.";
            }

            return RedirectToAction("Dashboard", "Home");
        }

        // POST: Manager replies to a student message
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,Admin")]
        public async Task<IActionResult> Reply(int parentId, string body)
        {
            var user = await _userManager.GetUserAsync(User);
            var parent = await _context.StudentMessages.FindAsync(parentId);

            if (user == null || parent == null || string.IsNullOrWhiteSpace(body))
                return RedirectToAction("Dashboard", "Home");

            _context.StudentMessages.Add(new StudentMessage
            {
                SenderId = user.Id,
                SenderName = user.FullName,
                SenderRole = "Manager",
                CompanyId = parent.CompanyId,
                Body = body.Trim(),
                SentAt = DateTime.UtcNow,
                ParentMessageId = parentId
            });
            await _context.SaveChangesAsync();
            TempData["MsgSuccess"] = "Reply sent.";

            return RedirectToAction("Dashboard", "Home");
        }
    }
}
