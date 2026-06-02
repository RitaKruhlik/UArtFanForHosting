// VIEWMODEL - writer dashboard, article form, and writer report shapes
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace UArtFan.ViewModels
{
    public class WriterDashboardViewModel
    {
        public string PenName { get; set; } = "";
        public int TotalArticles { get; set; }
        public int TotalLikes { get; set; }
        public int TotalComments { get; set; }
        public List<UArtFan.Models.Article> RecentArticles { get; set; } = new();
        public List<UArtFan.Models.ArticleComment> RecentComments { get; set; } = new();
    }

    public class WriterArticleFormViewModel
    {
        public int ArticleID { get; set; }

        [Required]
        public string Title { get; set; } = "";

        [Required]
        public string ArticleText { get; set; } = "";

        public int? EventID { get; set; }
        public string? ImageUrl { get; set; }
        public IFormFile? ImageFile { get; set; }
        public List<int> TagIDs { get; set; } = new();
    }

    public class WriterReportRowViewModel
    {
        public string ArticleTitle { get; set; } = "";
        public DateTime PublishedAt { get; set; }
        public int ViewsCount { get; set; }
        public int LikesCount { get; set; }
        public int CommentsCount { get; set; }
        public List<UArtFan.Models.ArticleComment> LatestComments { get; set; } = new();
    }

    public class WriterAnalyticsViewModel
    {
        public int TotalArticles { get; set; }
        public int TotalViews { get; set; }
        public int TotalLikes { get; set; }
        public int TotalComments { get; set; }
        public string TopArticleTitle { get; set; } = "No articles yet";
        public List<WriterReportRowViewModel> Rows { get; set; } = new();
    }

    public class ArticleDetailsViewModel
    {
        public UArtFan.Models.Article Article { get; set; } = new();
        public List<UArtFan.Models.Article> RelatedArticles { get; set; } = new();
        public bool IsLikedByCurrentUser { get; set; }
    }

    public class PublicWriterBlogViewModel
    {
        public UArtFan.Models.Writer Writer { get; set; } = new();
        public List<UArtFan.Models.Article> Articles { get; set; } = new();
    }
}
