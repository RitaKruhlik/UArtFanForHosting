# Code Summary for UArtFan

## C# Files

- `Program.cs` - App startup and service registration, config builder, middleware pipeline.
- `Data/AppDbContext.cs` - EF Core DbContext and DbSets for domain entities.

### Migrations
- `Migrations/AppDbContextModelSnapshot.cs` - EF model snapshot for migrations.
- `Migrations/20260515171338_InitialCreate.cs` - Initial database schema definition.
- `Migrations/20260515171338_InitialCreate.Designer.cs` - Designer metadata for initial migration.
- `Migrations/20260516014706_AddRecommendationsAndOnboarding.cs` - Adds recommendation and onboarding fields.
- `Migrations/20260516014706_AddRecommendationsAndOnboarding.Designer.cs` - Designer metadata for onboarding migration.
- `Migrations/20260517092115_AddArticleEventLink.cs` - Adds link between articles and events.
- `Migrations/20260517092115_AddArticleEventLink.Designer.cs` - Designer metadata for article-event link.
- `Migrations/20260517141840_EnsureContentReportsTable.cs` - Ensures content report table exists.
- `Migrations/20260517141840_EnsureContentReportsTable.Designer.cs` - Designer metadata for content reports.
- `Migrations/20260517145257_DropEventLikes.cs` - Drops event likes table.
- `Migrations/20260517145257_DropEventLikes.Designer.cs` - Designer metadata for dropping event likes.

### Controllers
- `Controllers/AccountController.cs` - Handles login, registration, and account session flows.
- `Controllers/WriterController.cs` - Writer UI for articles, analytics, and writer-specific content.
- `Controllers/TicketsController.cs` - Ticket purchase, reservation, and ticket list endpoints.
- `Controllers/SearchController.cs` - Search page and filter handling.
- `Controllers/RecommendationsController.cs` - Recommendation actions and feedback handlers.
- `Controllers/ProfileController.cs` - User profile viewing and editing.
- `Controllers/OrganizerController.cs` - Organizer event and venue management.
- `Controllers/OnboardingController.cs` - Onboarding preferences and tag selection.
- `Controllers/HomeController.cs` - Home page, landing content, and language/city filters.
- `Controllers/EventsController.cs` - Exhibition details, listing, and event actions.
- `Controllers/ArticlesController.cs` - Public article pages and article details.
- `Controllers/AdminController.cs` - Admin dashboard and management pages.

### Models
- `Models/Writer.cs` - Writer entity for author profiles.
- `Models/Venue.cs` - Venue entity for exhibition locations.
- `Models/UserTagPreference.cs` - Tag preferences saved per user.
- `Models/UserProfile.cs` - User profile entity for display and settings.
- `Models/UserOnboarding.cs` - Stores onboarding choices and tags.
- `Models/UserHiddenEvent.cs` - Tracks events hidden by a user.
- `Models/UserHiddenArticle.cs` - Tracks articles hidden by a user.
- `Models/User.cs` - User account entity.
- `Models/Ticket.cs` - Ticket reservations and purchase data.
- `Models/Tag.cs` - Tag entity used by events and articles.
- `Models/Role.cs` - Role entity for authorization.
- `Models/Organizer.cs` - Organizer profile entity.
- `Models/Organization.cs` - Organization entity.
- `Models/EventView.cs` - Event view tracking record.
- `Models/EventTag.cs` - Many-to-many join between events and tags.
- `Models/Event.cs` - Exhibition event entity.
- `Models/ErrorViewModel.cs` - Error page data carrier.
- `Models/ContentReport.cs` - Reports for abusive or invalid content.
- `Models/ArticleView.cs` - Article view tracking record.
- `Models/ArticleTag.cs` - Many-to-many join between articles and tags.
- `Models/ArticleLike.cs` - Article like entity.
- `Models/ArticleComment.cs` - Article comment entity.
- `Models/Article.cs` - Article entity.

### Services
- `Services/RecommendationService.cs` - Recommendation logic for event suggestions.

### ViewModels
- `ViewModels/WriterViewModels.cs` - Writer page form and dashboard models.
- `ViewModels/SearchViewModels.cs` - Search page models.
- `ViewModels/RegisterViewModel.cs` - Registration form model.
- `ViewModels/ProfileViewModels.cs` - Profile edit page models.
- `ViewModels/OrganizerViewModels.cs` - Event and venue form models for organizer pages.
- `ViewModels/LoginViewModel.cs` - Login form model.
- `ViewModels/AdminViewModels.cs` - Admin dashboard and management models.

## Razor View Files

### Shared
- `Views/_ViewImports.cshtml` - Imports namespaces and tag helpers for views.
- `Views/_ViewStart.cshtml` - Sets layout and global view configuration.
- `Views/Shared/_Layout.cshtml` - Main application layout, navigation, and CSS references.
- `Views/Shared/Error.cshtml` - Error display page.
- `Views/Shared/_ValidationScriptsPartial.cshtml` - Validation script includes.

### Home
- `Views/Home/Index.cshtml` - Home page with hero carousel, recommendations, filters, and event grid.
- `Views/Home/Privacy.cshtml` - Privacy policy page.

### Account
- `Views/Account/Register.cshtml` - User registration form page.
- `Views/Account/Login.cshtml` - Login form page.

### Articles
- `Views/Articles/Index.cshtml` - Public list of articles.
- `Views/Articles/Details.cshtml` - Article detail page with comments.
- `Views/Articles/Writer.cshtml` - Writer-byline articles list page.

### Events
- `Views/Events/Details.cshtml` - Exhibition detail page.

### Tickets
- `Views/Tickets/MyTickets.cshtml` - User ticket listing page.

### Profile
- `Views/Profile/Edit.cshtml` - User profile edit page.

### Search
- `Views/Search/Index.cshtml` - Search results and filters page.

### Organizer
- `Views/Organizer/Index.cshtml` - Organizer dashboard overview.
- `Views/Organizer/Events.cshtml` - Organizer event list page.
- `Views/Organizer/CreateEvent.cshtml` - New event form page.
- `Views/Organizer/EditEvent.cshtml` - Event editing page.
- `Views/Organizer/Venues.cshtml` - Venue list page.
- `Views/Organizer/CreateVenue.cshtml` - New venue form page.
- `Views/Organizer/EditVenue.cshtml` - Venue editing page.
- `Views/Organizer/Reports.cshtml` - Organizer reports page.
- `Views/Organizer/Analytics.cshtml` - Organizer analytics page.
- `Views/Organizer/_EventForm.cshtml` - Event form partial used by create/edit pages.
- `Views/Organizer/_VenueForm.cshtml` - Venue form partial used by create/edit pages.
- `Views/Organizer/_OrganizerNav.cshtml` - Organizer navigation partial.

### Writer
- `Views/Writer/Index.cshtml` - Writer dashboard overview.
- `Views/Writer/Articles.cshtml` - Writer’s article list page.
- `Views/Writer/CreateArticle.cshtml` - New article form page.
- `Views/Writer/EditArticle.cshtml` - Article editing page.
- `Views/Writer/Analytics.cshtml` - Writer analytics page.
- `Views/Writer/Reports.cshtml` - Writer reports page.
- `Views/Writer/_ArticleForm.cshtml` - Article form partial used by create/edit pages.
- `Views/Writer/_WriterNav.cshtml` - Writer navigation partial.

### Admin
- `Views/Admin/Index.cshtml` - Admin dashboard home.
- `Views/Admin/Events.cshtml` - Admin event management page.
- `Views/Admin/Users.cshtml` - Admin user management page.
- `Views/Admin/Tickets.cshtml` - Admin ticket management page.
- `Views/Admin/Reports.cshtml` - Admin content report page.
- `Views/Admin/Venues.cshtml` - Admin venue management page.
- `Views/Admin/Organizations.cshtml` - Admin organizations page.
- `Views/Admin/CreateWriterProfile.cshtml` - Admin create writer profile page.
- `Views/Admin/CreateOrganizerProfile.cshtml` - Admin create organizer page.
- `Views/Admin/CreateOrganization.cshtml` - Admin create organization page.
- `Views/Admin/Articles.cshtml` - Admin article moderation page.
- `Views/Admin/Analytics.cshtml` - Admin analytics dashboard.

## JavaScript Files
- `wwwroot/js/site.js` - Main frontend script for search, exhibition filters, carousel, and UI behavior.
- `wwwroot/lib/jquery/dist/jquery.js` - jQuery core library.
- `wwwroot/lib/jquery/dist/jquery.min.js` - Minified jQuery core.
- `wwwroot/lib/jquery/dist/jquery.slim.js` - Slim build of jQuery.
- `wwwroot/lib/jquery/dist/jquery.slim.min.js` - Minified slim jQuery.
- `wwwroot/lib/jquery-validation/dist/jquery.validate.js` - jQuery validation library.
- `wwwroot/lib/jquery-validation/dist/jquery.validate.min.js` - Minified jQuery validation.
- `wwwroot/lib/jquery-validation/dist/additional-methods.js` - Additional validation methods.
- `wwwroot/lib/jquery-validation/dist/additional-methods.min.js` - Minified additional validation methods.
- `wwwroot/lib/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.js` - ASP.NET unobtrusive validation.
- `wwwroot/lib/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js` - Minified unobtrusive validation.
- `wwwroot/lib/bootstrap/dist/js/bootstrap.js` - Bootstrap JavaScript.
- `wwwroot/lib/bootstrap/dist/js/bootstrap.min.js` - Minified Bootstrap.
- `wwwroot/lib/bootstrap/dist/js/bootstrap.bundle.js` - Bootstrap with bundled dependencies.
- `wwwroot/lib/bootstrap/dist/js/bootstrap.esm.js` - Bootstrap ES module build.
- `wwwroot/lib/bootstrap/dist/js/bootstrap.esm.min.js` - Minified ES module build.

## Notes on current changes
- `Views/Home/Index.cshtml` has small inline notes for the hero section and auto-advance logic.
- `wwwroot/js/site.js` has short notes for search toggling, tab selection, and filter application.

## How to read this file
- Each bullet is the purpose of one source file.
- Use this as a quick reference when editing controllers, views, or frontend logic.
