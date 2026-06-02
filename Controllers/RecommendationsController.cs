// CONTROLLER - recommendation feedback and hide actions
using Microsoft.AspNetCore.Mvc;
using UArtFan.Data;
using UArtFan.Services;

namespace UArtFan.Controllers
{
    public class RecommendationsController : Controller
    {
        private readonly RecommendationService _recommendations;
        private readonly AppDbContext _context;

        public RecommendationsController(RecommendationService recommendations, AppDbContext context)
        {
            _recommendations = recommendations;
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NotInterestedEvent(int eventId)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            await _recommendations.HideEvent(userId.Value, eventId);
            await _context.SaveChangesAsync();

            return RedirectBack();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NotInterestedArticle(int articleId)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            await _recommendations.HideArticle(userId.Value, articleId);
            await _context.SaveChangesAsync();

            return RedirectBack();
        }

        private IActionResult RedirectBack()
        {
            var referer = Request.Headers.Referer.ToString();
            return string.IsNullOrWhiteSpace(referer)
                ? RedirectToAction("Index", "Home")
                : Redirect(referer);
        }
    }
}
