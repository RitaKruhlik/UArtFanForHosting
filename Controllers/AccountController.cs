// CONTROLLER - login registration and account session routes
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.ViewModels;

namespace UArtFan.Controllers
{
    public class AccountController : Controller
    {
        private const string UserIdSessionKey = "UserID";
        private const string UsernameSessionKey = "Username";
        private const string RoleNameSessionKey = "RoleName";
        private const string AvatarUrlSessionKey = "AvatarUrl";

        private readonly AppDbContext _context;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (HttpContext.Session.GetInt32(UserIdSessionKey).HasValue)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            var email = (model.Email ?? "").Trim();
            var normalizedEmail = email.ToLower();

            if (!string.IsNullOrEmpty(email) &&
                await _context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already registered.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var visitorRole = await _context.Roles
                .SingleOrDefaultAsync(r => r.RoleName == "Visitor");

            if (visitorRole == null)
            {
                ModelState.AddModelError("", "Visitor role was not found.");
                return View(model);
            }

            var user = new User
            {
                RoleID = visitorRole.RoleID,
                Username = model.Username.Trim(),
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _context.UserOnboardings.Add(new UserOnboarding { UserID = user.UserID });
            await _context.SaveChangesAsync();

            SignUserIn(user.UserID, user.Username, visitorRole.RoleName);

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (HttpContext.Session.GetInt32(UserIdSessionKey).HasValue)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            var normalizedEmail = email.ToLower();
            var user = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.UserProfile)
                .SingleOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (user == null || !IsPasswordValid(model.Password, user.PasswordHash, out var shouldRehash))
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            if (shouldRehash)
            {
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
                await _context.SaveChangesAsync();
            }

            SignUserIn(user.UserID, user.Username, user.Role?.RoleName ?? "", user.UserProfile?.AvatarUrl);

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        private void SignUserIn(int userId, string username, string roleName, string? avatarUrl = null)
        {
            HttpContext.Session.SetInt32(UserIdSessionKey, userId);
            HttpContext.Session.SetString(UsernameSessionKey, username);
            HttpContext.Session.SetString(RoleNameSessionKey, roleName);
            HttpContext.Session.SetString(AvatarUrlSessionKey, string.IsNullOrWhiteSpace(avatarUrl) ? "/images/logo.png" : avatarUrl);
        }

        private static bool IsPasswordValid(string password, string storedPasswordHash, out bool shouldRehash)
        {
            shouldRehash = false;

            if (string.IsNullOrWhiteSpace(storedPasswordHash))
            {
                return false;
            }

            try
            {
                return BCrypt.Net.BCrypt.Verify(password, storedPasswordHash);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                if (password == storedPasswordHash)
                {
                    shouldRehash = true;
                    return true;
                }

                return false;
            }
        }
    }
}
