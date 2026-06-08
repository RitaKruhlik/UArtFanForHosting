// CONTROLLER - public article pages and comment actions
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.Services;
using UArtFan.ViewModels;

namespace UArtFan.Controllers
{
    public class ArticlesController : Controller
    {
        private const string UserIdSessionKey = "UserID";
        private const string RoleNameSessionKey = "RoleName";

        private static readonly string[] BannedWords =
        {
            "badword",
            "spam",
            "scam",
        };

        private readonly AppDbContext _context;
        private readonly RecommendationService _recommendations;

        public ArticlesController(AppDbContext context, RecommendationService recommendations)
        {
            _context = context;
            _recommendations = recommendations;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? query = null, string? tag = null)
        {
            var articlesQuery = _context.Articles
                .Include(a => a.Writer)
                    .ThenInclude(w => w!.User)
                        .ThenInclude(u => u!.UserProfile)
                .Include(a => a.ArticleLikes)
                .Include(a => a.ArticleComments)
                .Include(a => a.ArticleTags)
                    .ThenInclude(at => at.Tag)
                .Include(a => a.Event)
                    .ThenInclude(e => e!.Venue)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(query))
            {
                var normalizedQuery = query.Trim().ToLower();
                articlesQuery = articlesQuery.Where(a =>
                    a.Title.ToLower().Contains(normalizedQuery) ||
                    a.ArticleText.ToLower().Contains(normalizedQuery) ||
                    (a.Writer != null && a.Writer.PenName.ToLower().Contains(normalizedQuery)));
            }

            if (!string.IsNullOrWhiteSpace(tag))
            {
                articlesQuery = articlesQuery.Where(a =>
                    a.ArticleTags.Any(at => at.Tag != null && at.Tag.TagName == tag));
            }

            var articles = await articlesQuery
                .OrderByDescending(a => a.PublishedAt)
                .ToListAsync();

            ViewBag.Query = query ?? "";
            ViewBag.SelectedTag = tag ?? "";
            ViewBag.Tags = await _context.ArticleTags
                .Where(at => at.Tag != null)
                .GroupBy(at => at.Tag!.TagName)
                .Select(group => new
                {
                    Name = group.Key,
                    Count = group.Select(at => at.ArticleID).Distinct().Count()
                })
                .OrderByDescending(tagInfo => tagInfo.Count)
                .ThenBy(tagInfo => tagInfo.Name)
                .Take(12)
                .ToListAsync();

            return View(articles);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Details), new { id }) });
            }

            var article = await _context.Articles
                .Include(a => a.Writer)
                    .ThenInclude(w => w!.User)
                        .ThenInclude(u => u!.UserProfile)
                .Include(a => a.ArticleComments)
                    .ThenInclude(c => c.User)
                        .ThenInclude(u => u!.UserProfile)
                .Include(a => a.ArticleLikes)
                .Include(a => a.ArticleTags)
                    .ThenInclude(at => at.Tag)
                .Include(a => a.Event)
                    .ThenInclude(e => e!.Venue)
                .SingleOrDefaultAsync(a => a.ArticleID == id);

            if (article == null) return NotFound();

            if (userId.HasValue)
            {
                await _recommendations.TrackArticleView(userId.Value, id);
                await _context.SaveChangesAsync();
            }

            var model = new ArticleDetailsViewModel
            {
                Article = article,
                IsLikedByCurrentUser = userId.HasValue && article.ArticleLikes.Any(l => l.UserID == userId.Value),
                RelatedArticles = await _context.Articles
                    .Where(a => a.ArticleID != id)
                    .OrderByDescending(a => a.PublishedAt)
                    .Take(4)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Writer(int id)
        {
            var writer = await _context.Writers
                .Include(w => w.User)
                    .ThenInclude(u => u!.UserProfile)
                .SingleOrDefaultAsync(w => w.WriterID == id);

            if (writer == null) return NotFound();

            var articles = await _context.Articles
                .Where(a => a.WriterID == id)
                .Include(a => a.ArticleLikes)
                .Include(a => a.ArticleComments)
                .Include(a => a.ArticleTags)
                    .ThenInclude(at => at.Tag)
                .Include(a => a.Event)
                .OrderByDescending(a => a.PublishedAt)
                .ToListAsync();

            return View("Writer", new PublicWriterBlogViewModel
            {
                Writer = writer,
                Articles = articles
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int articleId, string commentText)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var articleExists = await _context.Articles.AnyAsync(a => a.ArticleID == articleId);
            if (!articleExists) return NotFound();

            var filteredText = FilterComment(commentText ?? "");
            if (string.IsNullOrWhiteSpace(filteredText))
            {
                TempData["ErrorMessage"] = "Comment cannot be empty.";
                return RedirectToAction(nameof(Details), new { id = articleId });
            }

            if (LooksLikeSpam(filteredText))
            {
                TempData["ErrorMessage"] = "Comment was blocked as spam.";
                return RedirectToAction(nameof(Details), new { id = articleId });
            }

            _context.ArticleComments.Add(new ArticleComment
            {
                ArticleID = articleId,
                UserID = userId.Value,
                CommentText = filteredText,
                PostedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            await _recommendations.AddPreferenceScoreForArticle(userId.Value, articleId, 2);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = articleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int commentId)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var roleName = HttpContext.Session.GetString(RoleNameSessionKey);
            if (roleName != "Administrator")
            {
                TempData["ErrorMessage"] = "Administrator access is required.";
                return RedirectToAction("Index", "Home");
            }

            var comment = await _context.ArticleComments.SingleOrDefaultAsync(c => c.CommentID == commentId);
            if (comment == null) return NotFound();

            var articleId = comment.ArticleID;
            _context.ArticleComments.Remove(comment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Comment deleted.";
            return RedirectToAction(nameof(Details), new { id = articleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLike(int articleId)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var like = await _context.ArticleLikes.SingleOrDefaultAsync(l => l.ArticleID == articleId && l.UserID == userId.Value);
            if (like == null)
            {
                _context.ArticleLikes.Add(new ArticleLike { ArticleID = articleId, UserID = userId.Value, LikedAt = DateTime.Now });
                await _recommendations.AddPreferenceScoreForArticle(userId.Value, articleId, 2);
            }
            else
            {
                _context.ArticleLikes.Remove(like);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = articleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Dislike(int articleId)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var articleExists = await _context.Articles.AnyAsync(a => a.ArticleID == articleId);
            if (!articleExists) return NotFound();

            await _recommendations.AddPreferenceScoreForArticle(userId.Value, articleId, -2);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = articleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Report(int articleId, string category, string reason)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var articleExists = await _context.Articles.AnyAsync(a => a.ArticleID == articleId);
            if (!articleExists) return NotFound();

            _context.ContentReports.Add(new ContentReport
            {
                ReporterUserID = userId.Value,
                ArticleID = articleId,
                ContentType = "Article",
                Category = string.IsNullOrWhiteSpace(category) ? "Other" : category.Trim(),
                Reason = string.IsNullOrWhiteSpace(reason) ? "No details provided." : reason.Trim(),
                Status = "Open",
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Report submitted.";
            return RedirectToAction(nameof(Details), new { id = articleId });
        }

        private static string FilterComment(string text)
        {
            var filtered = text.Trim();
            foreach (var word in BannedWords)
            {
                filtered = Regex.Replace(
                    filtered,
                    "\\b" + System.Text.RegularExpressions.Regex.Escape(word) + "\\b",
                    new string('*', word.Length),
                    RegexOptions.IgnoreCase);
            }

            return filtered;
        }

        private static bool LooksLikeSpam(string text)
        {
            var urlCount = Regex.Matches(text, @"https?://|www\.", RegexOptions.IgnoreCase).Count;
            if (urlCount > 1) return true;

            var repeatedCharacters = Regex.IsMatch(text, @"(.)\1{8,}");
            if (repeatedCharacters) return true;

            var normalizedWords = Regex.Matches(text.ToLowerInvariant(), @"\b[\p{L}\p{N}]+\b")
                .Select(match => match.Value)
                .ToList();

            if (normalizedWords.Count >= 8)
            {
                var mostRepeated = normalizedWords
                    .GroupBy(word => word)
                    .Max(group => group.Count());

                if (mostRepeated >= 5) return true;
            }

            return false;
        }

    }
}
