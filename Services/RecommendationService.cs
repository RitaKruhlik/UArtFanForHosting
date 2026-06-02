// SERVICE - recommendation logic for user preferences and events
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using UArtFan.Data;
using UArtFan.Models;

namespace UArtFan.Services
{
    public class RecommendationService
    {
        private readonly AppDbContext _context;

        public RecommendationService(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddPreferenceScore(int userId, int tagId, double amount)
        {
            var preference = await _context.UserTagPreferences
                .SingleOrDefaultAsync(p => p.UserID == userId && p.TagID == tagId);

            if (preference == null)
            {
                _context.UserTagPreferences.Add(new UserTagPreference
                {
                    UserID = userId,
                    TagID = tagId,
                    Score = amount
                });
            }
            else
            {
                preference.Score += amount;
            }
        }

        public async Task AddPreferenceScoreForEvent(int userId, int eventId, double amount)
        {
            var tagIds = await _context.EventTags
                .Where(et => et.EventID == eventId)
                .Select(et => et.TagID)
                .Distinct()
                .ToListAsync();

            foreach (var tagId in tagIds)
            {
                await AddPreferenceScore(userId, tagId, amount);
            }
        }

        public async Task AddPreferenceScoreForArticle(int userId, int articleId, double amount)
        {
            var tagIds = await _context.ArticleTags
                .Where(at => at.ArticleID == articleId)
                .Select(at => at.TagID)
                .Distinct()
                .ToListAsync();

            foreach (var tagId in tagIds)
            {
                await AddPreferenceScore(userId, tagId, amount);
            }
        }

        public async Task TrackArticleView(int userId, int articleId)
        {
            _context.ArticleViews.Add(new ArticleView { UserID = userId, ArticleID = articleId, ViewedAt = DateTime.Now });
            await AddPreferenceScoreForArticle(userId, articleId, 1);
        }

        public async Task TrackEventView(int userId, int eventId)
        {
            _context.EventViews.Add(new EventView { UserID = userId, EventID = eventId, ViewedAt = DateTime.Now });
            await AddPreferenceScoreForEvent(userId, eventId, 1);
        }

        public async Task<List<Event>> GetRecommendedEvents(int userId, string? city, int take)
        {
            var preferences = await _context.UserTagPreferences
                .Where(p => p.UserID == userId)
                .ToDictionaryAsync(p => p.TagID, p => p.Score);

            if (preferences.Count == 0)
            {
                return await GetPopularEvents(city, take, userId);
            }

            var hiddenIds = await GetHiddenEventIds(userId);

            var events = await BaseUpcomingEvents(city)
                .Where(e => !hiddenIds.Contains(e.EventID))
                .Include(e => e.EventTags)
                .Include(e => e.Tickets)
                .Include(e => e.Venue)
                .AsSplitQuery()
                .ToListAsync();

            var viewCounts = await GetEventViewCounts();

            var recommended = events
                .Select(e => new
                {
                    Event = e,
                    Score = e.EventTags.Sum(et => preferences.TryGetValue(et.TagID, out var score) ? score : 0)
                        + e.Tickets.Count
                        + (viewCounts.TryGetValue(e.EventID, out var views) ? views : 0)
                })
                .Where(e => e.Score > 0)
                .OrderByDescending(e => e.Score)
                .ThenBy(e => e.Event.StartDate)
                .Select(e => e.Event)
                .Take(take)
                .ToList();

            if (recommended.Count < take)
            {
                var popular = await GetPopularEvents(city, take, userId);
                recommended.AddRange(popular.Where(e => recommended.All(r => r.EventID != e.EventID)).Take(take - recommended.Count));
            }

            return recommended;
        }

        public async Task<List<Event>> GetPopularEvents(string? city, int take, int? userId = null)
        {
            var hiddenIds = userId.HasValue
                ? await GetHiddenEventIds(userId.Value)
                : new List<int>();

            var events = await BaseUpcomingEvents(city)
                .Where(e => !hiddenIds.Contains(e.EventID))
                .Include(e => e.Tickets)
                .Include(e => e.Venue)
                .AsSplitQuery()
                .ToListAsync();

            var viewCounts = await GetEventViewCounts();

            return events
                .OrderByDescending(e => e.Tickets.Count + (viewCounts.TryGetValue(e.EventID, out var views) ? views : 0))
                .ThenBy(e => e.StartDate)
                .Take(take)
                .ToList();
        }

        public async Task HideEvent(int userId, int eventId)
        {
            var hidden = await _context.UserHiddenEvents.SingleOrDefaultAsync(h => h.UserID == userId && h.EventID == eventId);
            if (hidden == null)
            {
                _context.UserHiddenEvents.Add(new UserHiddenEvent { UserID = userId, EventID = eventId, HiddenAt = DateTime.Now });
            }
            else
            {
                hidden.HiddenAt = DateTime.Now;
            }

            await AddPreferenceScoreForEvent(userId, eventId, -4);
        }

        public async Task HideArticle(int userId, int articleId)
        {
            var hidden = await _context.UserHiddenArticles.SingleOrDefaultAsync(h => h.UserID == userId && h.ArticleID == articleId);
            if (hidden == null)
            {
                _context.UserHiddenArticles.Add(new UserHiddenArticle { UserID = userId, ArticleID = articleId, HiddenAt = DateTime.Now });
            }
            else
            {
                hidden.HiddenAt = DateTime.Now;
            }

            await AddPreferenceScoreForArticle(userId, articleId, -3);
        }

        private IQueryable<Event> BaseUpcomingEvents(string? city)
        {
            var query = _context.Events
                .Where(e => e.EndDate >= DateTime.Now)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(city) && city != "All cities")
            {
                query = query.Where(e => e.City == city || (e.Venue != null && e.Venue.City == city));
            }

            return query;
        }

        private async Task<List<int>> GetHiddenEventIds(int userId)
        {
            try
            {
                return await _context.UserHiddenEvents
                    .Where(h => h.UserID == userId)
                    .Select(h => h.EventID)
                    .ToListAsync();
            }
            catch (SqlException ex) when (ex.Number == 208)
            {
                return new List<int>();
            }
        }

        private async Task<Dictionary<int, int>> GetEventViewCounts()
        {
            try
            {
                return await _context.EventViews
                    .GroupBy(v => v.EventID)
                    .Select(g => new { EventID = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(v => v.EventID, v => v.Count);
            }
            catch (SqlException ex) when (ex.Number == 208)
            {
                return new Dictionary<int, int>();
            }
        }
    }
}
