// CONTROLLER - user profile editing and display
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.ViewModels;

namespace UArtFan.Controllers
{
    public class ProfileController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var user = await _context.Users
                .Include(u => u.UserProfile)
                .SingleOrDefaultAsync(u => u.UserID == userId.Value);

            if (user == null) return NotFound();

            return View(new EditProfileViewModel
            {
                Username = user.Username,
                Email = user.Email,
                Bio = user.UserProfile?.Bio,
                Location = user.UserProfile?.Location,
                AvatarUrl = user.UserProfile?.AvatarUrl
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var user = await _context.Users
                .Include(u => u.UserProfile)
                .SingleOrDefaultAsync(u => u.UserID == userId.Value);

            if (user == null) return NotFound();

            var emailExists = await _context.Users.AnyAsync(u => u.UserID != user.UserID && u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError(nameof(model.Email), "Email is already used.");
            }

            if (!ModelState.IsValid) return View(model);

            user.Username = model.Username.Trim();
            user.Email = model.Email.Trim();

            user.UserProfile ??= new UserProfile { UserID = user.UserID };
            user.UserProfile.Bio = model.Bio;
            user.UserProfile.Location = model.Location;
            user.UserProfile.AvatarUrl = await SaveAvatar(model.AvatarFile) ?? model.AvatarUrl;

            var writer = await _context.Writers.SingleOrDefaultAsync(w => w.UserID == user.UserID);
            if (writer != null)
            {
                writer.PenName = user.Username;
            }

            await _context.SaveChangesAsync();
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("AvatarUrl", string.IsNullOrWhiteSpace(user.UserProfile.AvatarUrl) ? "/images/logo.png" : user.UserProfile.AvatarUrl);
            TempData["SuccessMessage"] = "Profile updated.";
            return RedirectToAction(nameof(Edit));
        }

        private async Task<string?> SaveAvatar(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            var extension = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{extension}";
            var relativeFolder = Path.Combine("images", "avatars");
            var absoluteFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
            Directory.CreateDirectory(absoluteFolder);

            var absolutePath = Path.Combine(absoluteFolder, fileName);
            await using var stream = System.IO.File.Create(absolutePath);
            await file.CopyToAsync(stream);

            return "/" + relativeFolder.Replace("\\", "/") + "/" + fileName;
        }
    }
}
