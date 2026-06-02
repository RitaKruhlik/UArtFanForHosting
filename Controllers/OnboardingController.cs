// CONTROLLER - onboarding tag preferences and user setup
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.Services;

namespace UArtFan.Controllers
{
    public class OnboardingController : Controller
    {
        private readonly AppDbContext _context;
        private readonly RecommendationService _recommendations;

        public OnboardingController(AppDbContext context, RecommendationService recommendations)
        {
            _context = context;
            _recommendations = recommendations;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePreferences(int[] tagIds)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            foreach (var tagId in tagIds.Distinct())
            {
                await _recommendations.AddPreferenceScore(userId.Value, tagId, 5);
            }

            var onboarding = await _context.UserOnboardings.SingleOrDefaultAsync(o => o.UserID == userId.Value);
            if (onboarding == null)
            {
                _context.UserOnboardings.Add(new UserOnboarding { UserID = userId.Value, CompletedAt = DateTime.Now });
            }
            else
            {
                onboarding.CompletedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Skip()
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var onboarding = await _context.UserOnboardings.SingleOrDefaultAsync(o => o.UserID == userId.Value);
            if (onboarding == null)
            {
                _context.UserOnboardings.Add(new UserOnboarding { UserID = userId.Value, SkippedAt = DateTime.Now });
            }
            else
            {
                onboarding.SkippedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}
