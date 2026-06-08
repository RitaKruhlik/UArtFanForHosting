// CONTROLLER - writer article management and analytics
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.ViewModels;

namespace UArtFan.Controllers
{
    public class WriterController : Controller
    {
        private const string UserIdSessionKey = "UserID";
        private const string RoleNameSessionKey = "RoleName";

        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public WriterController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);

            if (!userId.HasValue)
            {
                context.Result = RedirectToAction("Login", "Account");
                return;
            }

            base.OnActionExecuting(context);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Writer profile is required. Ask admin to create a writer profile for your account.");

            var articles = ScopedArticles(scope);
            var model = new WriterDashboardViewModel
            {
                PenName = scope.PenName,
                TotalArticles = await articles.CountAsync(),
                TotalLikes = await articles.SelectMany(a => a.ArticleLikes).CountAsync(),
                TotalComments = await articles.SelectMany(a => a.ArticleComments).CountAsync(),
                RecentArticles = await articles
                    .OrderByDescending(a => a.PublishedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentComments = await articles
                    .SelectMany(a => a.ArticleComments)
                    .Include(c => c.User)
                    .Include(c => c.Article)
                    .OrderByDescending(c => c.PostedAt)
                    .Take(5)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Articles()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Writer profile is required. Ask admin to create a writer profile for your account.");

            var articles = await ScopedArticles(scope)
                .Include(a => a.ArticleLikes)
                .Include(a => a.ArticleComments)
                .OrderByDescending(a => a.PublishedAt)
                .ToListAsync();

            return View(articles);
        }

        [HttpGet]
        public async Task<IActionResult> CreateArticle()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Writer profile is required. Ask admin to create a writer profile for your account.");

            await PopulateEventDropdown();
            await PopulateTagList();
            return View(new WriterArticleFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateArticle(WriterArticleFormViewModel model)
        {
            // CREATE: validate input, save article, then persist selected tags
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Writer profile is required. Ask admin to create a writer profile for your account.");

            if (!ModelState.IsValid)
            {
                await PopulateEventDropdown();
                await PopulateTagList(model.TagIDs);
                return View(model);
            }

            var writerId = scope.IsAdmin
                ? await _context.Writers.Select(w => w.WriterID).FirstOrDefaultAsync()
                : scope.WriterID;

            if (writerId == 0)
            {
                ModelState.AddModelError("", "No writer profile is available.");
                return View(model);
            }

            var newArticle = new Article
            {
                WriterID = writerId,
                EventID = model.EventID,
                Title = model.Title.Trim(),
                ArticleText = model.ArticleText.Trim(),
                ImageUrl = await SaveUpload(model.ImageFile) ?? model.ImageUrl,
                PublishedAt = DateTime.Now
            };

            _context.Articles.Add(newArticle);
            await _context.SaveChangesAsync();
            await UpdateArticleTags(newArticle.ArticleID, model.TagIDs);
            TempData["SuccessMessage"] = "Article created.";
            return RedirectToAction(nameof(Articles));
        }

        [HttpGet]
        public async Task<IActionResult> EditArticle(int id)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Writer profile is required. Ask admin to create a writer profile for your account.");

            var article = await ScopedArticles(scope).Include(a => a.ArticleTags).SingleOrDefaultAsync(a => a.ArticleID == id);
            if (article == null) return NotFound();

            await PopulateEventDropdown();
            return View(new WriterArticleFormViewModel
            {
                ArticleID = article.ArticleID,
                EventID = article.EventID,
                Title = article.Title,
                ArticleText = article.ArticleText,
                ImageUrl = article.ImageUrl
                , TagIDs = article.ArticleTags?.Select(at => at.TagID).ToList() ?? new List<int>()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditArticle(int id, WriterArticleFormViewModel model)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Writer profile is required. Ask admin to create a writer profile for your account.");

            var article = await ScopedArticles(scope).SingleOrDefaultAsync(a => a.ArticleID == id);
            if (article == null) return NotFound();
            if (!ModelState.IsValid)
            {
                await PopulateEventDropdown();
                await PopulateTagList(model.TagIDs);
                return View(model);
            }

            article.EventID = model.EventID;
            article.Title = model.Title.Trim();
            article.ArticleText = model.ArticleText.Trim();
            article.ImageUrl = await SaveUpload(model.ImageFile) ?? model.ImageUrl;

            await _context.SaveChangesAsync();
            await UpdateArticleTags(article.ArticleID, model.TagIDs);
            TempData["SuccessMessage"] = "Article updated.";
            return RedirectToAction(nameof(Articles));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteArticle(int id)
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Writer profile is required. Ask admin to create a writer profile for your account.");

            var article = await ScopedArticles(scope).SingleOrDefaultAsync(a => a.ArticleID == id);
            if (article == null) return NotFound();

            await RemoveArticleDependencies(article.ArticleID);
            _context.Articles.Remove(article);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Article deleted.";
            return RedirectToAction(nameof(Articles));
        }

        [HttpGet]
        public async Task<IActionResult> Analytics()
        {
            var scope = await GetScopeAsync();
            if (scope == null) return AccessDenied("Writer profile is required. Ask admin to create a writer profile for your account.");

            var articles = await ScopedArticles(scope)
                .Include(a => a.ArticleLikes)
                .Include(a => a.ArticleComments)
                    .ThenInclude(c => c.User)
                .OrderByDescending(a => a.PublishedAt)
                .ToListAsync();

            var rows = articles
                .Select(a => new WriterReportRowViewModel
                {
                    ArticleTitle = a.Title,
                    PublishedAt = a.PublishedAt,
                    ViewsCount = _context.ArticleViews.Count(v => v.ArticleID == a.ArticleID),
                    LikesCount = a.ArticleLikes.Count,
                    CommentsCount = a.ArticleComments.Count,
                    LatestComments = a.ArticleComments
                        .OrderByDescending(c => c.PostedAt)
                        .Take(3)
                        .ToList()
                })
                .ToList();

            var model = new WriterAnalyticsViewModel
            {
                TotalArticles = rows.Count,
                TotalViews = rows.Sum(row => row.ViewsCount),
                TotalLikes = rows.Sum(row => row.LikesCount),
                TotalComments = rows.Sum(row => row.CommentsCount),
                TopArticleTitle = rows
                    .OrderByDescending(row => row.ViewsCount)
                    .ThenByDescending(row => row.LikesCount + row.CommentsCount)
                    .Select(row => row.ArticleTitle)
                    .FirstOrDefault() ?? "No articles yet",
                Rows = rows
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult Reports()
        {
            return RedirectToAction(nameof(Analytics));
        }

        private IQueryable<Article> ScopedArticles(WriterScope scope)
        {
            var query = _context.Articles.AsQueryable();
            return scope.IsAdmin ? query : query.Where(a => a.WriterID == scope.WriterID);
        }

        private async Task<WriterScope?> GetScopeAsync()
        {
            var userId = HttpContext.Session.GetInt32(UserIdSessionKey);
            var roleName = HttpContext.Session.GetString(RoleNameSessionKey);
            if (!userId.HasValue) return null;

            if (roleName == "Administrator")
            {
                var writer = await _context.Writers.OrderBy(w => w.WriterID).FirstOrDefaultAsync();
                return writer == null ? null : new WriterScope(true, writer.WriterID, "Administrator");
            }

            var ownWriter = await _context.Writers.SingleOrDefaultAsync(w => w.UserID == userId.Value);
            return ownWriter == null ? null : new WriterScope(false, ownWriter.WriterID, ownWriter.PenName);
        }

        private async Task<string?> SaveUpload(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            var extension = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{extension}";
            var relativeFolder = Path.Combine("images", "articles");
            var absoluteFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
            Directory.CreateDirectory(absoluteFolder);

            var absolutePath = Path.Combine(absoluteFolder, fileName);
            await using var stream = System.IO.File.Create(absolutePath);
            await file.CopyToAsync(stream);

            return "/" + relativeFolder.Replace("\\", "/") + "/" + fileName;
        }

        private async Task PopulateEventDropdown()
        {
            var events = await _context.Events
                .OrderByDescending(e => e.StartDate)
                .Select(e => new
                {
                    e.EventID,
                    Label = e.Title + " (" + e.City + ", " + e.StartDate.ToString("MMM dd, yyyy") + ")"
                })
                .ToListAsync();

            ViewBag.Events = new SelectList(events, "EventID", "Label");
        }

        private async Task PopulateTagList(IEnumerable<int>? selected = null)
        {
            var tags = await _context.Tags.OrderBy(t => t.TagName).ToListAsync();
            ViewBag.Tags = new MultiSelectList(tags, "TagID", "TagName", selected);
        }

        private async Task UpdateArticleTags(int articleId, IEnumerable<int>? tagIds)
        {
            // TAG JOINS: remove old links, then add selected tag links
            tagIds ??= Array.Empty<int>();

            var existing = await _context.ArticleTags.Where(at => at.ArticleID == articleId).ToListAsync();
            _context.ArticleTags.RemoveRange(existing);

            var distinctIds = tagIds.Distinct();
            foreach (var tagId in distinctIds)
            {
                var tagExists = await _context.Tags.AnyAsync(t => t.TagID == tagId);
                if (tagExists)
                {
                    _context.ArticleTags.Add(new ArticleTag { ArticleID = articleId, TagID = tagId });
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task RemoveArticleDependencies(int articleId)
        {
            var articleTags = await _context.ArticleTags.Where(at => at.ArticleID == articleId).ToListAsync();
            var articleLikes = await _context.ArticleLikes.Where(al => al.ArticleID == articleId).ToListAsync();
            var articleComments = await _context.ArticleComments.Where(ac => ac.ArticleID == articleId).ToListAsync();
            var articleReports = await _context.ContentReports.Where(cr => cr.ArticleID == articleId).ToListAsync();
            var articleViews = await _context.ArticleViews.Where(av => av.ArticleID == articleId).ToListAsync();
            var hiddenArticles = await _context.UserHiddenArticles.Where(ha => ha.ArticleID == articleId).ToListAsync();

            _context.ArticleTags.RemoveRange(articleTags);
            _context.ArticleLikes.RemoveRange(articleLikes);
            _context.ArticleComments.RemoveRange(articleComments);
            _context.ContentReports.RemoveRange(articleReports);
            _context.ArticleViews.RemoveRange(articleViews);
            _context.UserHiddenArticles.RemoveRange(hiddenArticles);
        }

        private IActionResult AccessDenied(string message)
        {
            TempData["ErrorMessage"] = message;
            return RedirectToAction("Index", "Home");
        }

        private record WriterScope(bool IsAdmin, int WriterID, string PenName);
    }
}
