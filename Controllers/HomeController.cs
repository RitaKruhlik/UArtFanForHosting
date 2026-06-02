// CONTROLLER - home page data and filters
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UArtFan.Data;
using UArtFan.Models;
using UArtFan.Services;

namespace UArtFan.Controllers
{
    public class HomeController : Controller
    {
        private const string CitySessionKey = "SelectedCity";
        private const string LanguageSessionKey = "SelectedLanguage";

        private readonly AppDbContext _context;
        private readonly RecommendationService _recommendations;
        private static readonly string[] MediumTags =
        {
            "Contemporary Art", "Photography", "Painting", "Sculpture", "Performance",
            "Digital Art", "Street Art", "Installations"
        };

        private static readonly string[] StyleTags =
        {
            "Abstract", "Expressionist", "Figurative", "Geometric", "Impressionist",
            "Minimalist", "Pop Art", "Realist", "Surrealist", "Conceptual"
        };

        private static readonly Dictionary<string, (double Lat, double Lng)> CityCoordinates = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Kyiv"] = (50.4501, 30.5234),
            ["Kharkiv"] = (49.9935, 36.2304),
            ["Lviv"] = (49.8397, 24.0297),
            ["Odesa"] = (46.4825, 30.7233),
            ["Dnipro"] = (48.4647, 35.0462),
            ["Zaporizhzhia"] = (47.8388, 35.1396),
            ["Vinnytsia"] = (49.2331, 28.4682),
            ["Ivano-Frankivsk"] = (48.9226, 24.7111),
            ["Chernihiv"] = (51.4982, 31.2893),
            ["Uzhhorod"] = (48.6208, 22.2879)
        };

        public HomeController(AppDbContext context, RecommendationService recommendations)
        {
            _context = context;
            _recommendations = recommendations;
        }

        public async Task<IActionResult> Index(string? city = null, string? lang = null)
        {
            await EnsureDefaultTags();
            await EnsureKyivSampleExhibitions();
            await EnsureSampleArticles();

            if (!string.IsNullOrWhiteSpace(city))
            {
                HttpContext.Session.SetString(CitySessionKey, city);
            }

            if (!string.IsNullOrWhiteSpace(lang))
            {
                HttpContext.Session.SetString(LanguageSessionKey, lang);
            }

            var currentCity = HttpContext.Session.GetString(CitySessionKey) ?? "All cities";
            var currentLanguage = HttpContext.Session.GetString(LanguageSessionKey) ?? "EN";
            var normalizedCity = currentCity.Trim();

            var eventQuery = _context.Events
                .Include(e => e.Venue)
                    .ThenInclude(v => v!.Organization)
                .Include(e => e.EventTags)
                    .ThenInclude(et => et.Tag)
                .AsQueryable();

            if (!IsAllCities(normalizedCity))
            {
                eventQuery = eventQuery.Where(e => e.City == normalizedCity || (e.Venue != null && e.Venue.City == normalizedCity));
            }

            var today = DateTime.Today;
            var activeTagCounts = await eventQuery
                .Where(e => e.EndDate.Date >= today)
                .SelectMany(e => e.EventTags)
                .Where(et => et.Tag != null)
                .GroupBy(et => et.Tag!.TagName)
                .Select(group => new
                {
                    TagName = group.Key,
                    Count = group.Select(et => et.EventID).Distinct().Count()
                })
                .OrderBy(tag => tag.TagName)
                .ToDictionaryAsync(tag => tag.TagName, tag => tag.Count);
            var mediumTagSet = MediumTags.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var styleTagSet = StyleTags.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var filterTags = activeTagCounts
                .Where(tag => mediumTagSet.Contains(tag.Key))
                .ToDictionary(tag => tag.Key, tag => tag.Value);
            var styleTags = activeTagCounts
                .Where(tag => styleTagSet.Contains(tag.Key))
                .ToDictionary(tag => tag.Key, tag => tag.Value);

            var userId = HttpContext.Session.GetInt32("UserID");

            var topEvents = await eventQuery
                .OrderBy(e => e.StartDate)
                .Take(5)
                .ToListAsync();

            var events = await eventQuery
                .OrderBy(e => e.StartDate)
                .Take(8)
                .ToListAsync();

            var recommendedEvents = userId.HasValue
                ? await _recommendations.GetRecommendedEvents(userId.Value, currentCity, 6)
                : await _recommendations.GetPopularEvents(currentCity, 6);

            var articles = await _context.Articles
                .Include(a => a.Writer)
                .OrderByDescending(a => a.PublishedAt)
                .Take(4)
                .ToListAsync();

            var mapMarkers = BuildMapMarkers(events);

            ViewBag.TopEvents = topEvents;
            ViewBag.Events = events;
            ViewBag.Articles = articles;
            ViewBag.MapMarkers = mapMarkers;
            ViewBag.RecommendedEvents = recommendedEvents;
            ViewBag.SelectedCity = currentCity;
            ViewBag.SelectedLanguage = currentLanguage;
            ViewBag.MapCenter = GetCityCenter(currentCity, mapMarkers);
            ViewBag.FilterTags = filterTags;
            ViewBag.StyleTags = styleTags;
            ViewBag.ShowOnboarding = userId.HasValue && !await _context.UserOnboardings
                .AnyAsync(o => o.UserID == userId.Value && (o.CompletedAt != null || o.SkippedAt != null));
            ViewBag.OnboardingTags = await _context.Tags.OrderBy(t => t.TagName).ToListAsync();
            ViewBag.CityCenters = CityCoordinates.ToDictionary(kvp => kvp.Key, kvp => new { lat = kvp.Value.Lat, lng = kvp.Value.Lng });

            return View();
        }

        [HttpGet]
        public IActionResult SetCity(string city)
        {
            var selectedCity = NormalizeCity(city);
            HttpContext.Session.SetString(CitySessionKey, selectedCity);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult SetLanguage(string lang)
        {
            HttpContext.Session.SetString(LanguageSessionKey, string.Equals(lang, "UK", StringComparison.OrdinalIgnoreCase) ? "UK" : "EN");
            return RedirectToAction(nameof(Index));
        }

        private static bool IsAllCities(string city)
        {
            return string.IsNullOrWhiteSpace(city) || city.Equals("All cities", StringComparison.OrdinalIgnoreCase);
        }

        private async Task EnsureDefaultTags()
        {
            var defaultTags = MediumTags
                .Concat(StyleTags)
                .Concat(new[]
            {
                "Ukrainian Heritage", "War Art", "Young Artists"
            })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var existingTags = await _context.Tags
                .Select(t => t.TagName)
                .ToListAsync();
            var existingTagSet = existingTags.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missingTags = defaultTags
                .Where(tag => !existingTagSet.Contains(tag))
                .Select(tag => new Tag { TagName = tag })
                .ToList();

            if (!missingTags.Any()) return;

            _context.Tags.AddRange(missingTags);
            await _context.SaveChangesAsync();
        }

        private async Task EnsureKyivSampleExhibitions()
        {
            var organizerRole = await _context.Roles.SingleOrDefaultAsync(r => r.RoleName == "Organizer");
            if (organizerRole == null)
            {
                return;
            }

            var organization = await _context.Organizations
                .Include(o => o.Venues)
                .SingleOrDefaultAsync(o => o.Name == "UArtFan Kyiv Art Centre");

            if (organization == null)
            {
                organization = new Organization
                {
                    Name = "UArtFan Kyiv Art Centre",
                    Type = "Art centre",
                    Description = "Sample Kyiv art centre for testing exhibitions, filters, and map markers.",
                    Email = "kyiv@uartfan.test",
                    Phone = "+380 44 000 0000",
                    Website = "https://uartfan.test"
                };

                _context.Organizations.Add(organization);
                await _context.SaveChangesAsync();
            }

            var organizerUser = await _context.Users.SingleOrDefaultAsync(u => u.Email == "kyiv.organizer@uartfan.test");
            var ritaUser = await _context.Users
                .Include(u => u.Role)
                .SingleOrDefaultAsync(u => u.Email == "ritakruglik@gmail.com");

            Organizer? ritaOrganizer = null;
            if (ritaUser != null)
            {
                if (!string.Equals(ritaUser.Role?.RoleName, "Administrator", StringComparison.OrdinalIgnoreCase))
                {
                    ritaUser.RoleID = organizerRole.RoleID;
                }

                ritaOrganizer = await _context.Organizers.SingleOrDefaultAsync(o => o.UserID == ritaUser.UserID);
                if (ritaOrganizer == null)
                {
                    ritaOrganizer = new Organizer
                    {
                        UserID = ritaUser.UserID,
                        OrganizationID = organization.OrganizationID,
                        PositionTitle = "Organizer"
                    };

                    _context.Organizers.Add(ritaOrganizer);
                }
                else
                {
                    ritaOrganizer.OrganizationID = organization.OrganizationID;
                    ritaOrganizer.PositionTitle = string.IsNullOrWhiteSpace(ritaOrganizer.PositionTitle)
                        ? "Organizer"
                        : ritaOrganizer.PositionTitle;
                }

                await _context.SaveChangesAsync();
            }

            if (organizerUser == null)
            {
                organizerUser = new User
                {
                    RoleID = organizerRole.RoleID,
                    Username = "kyiv_organizer",
                    Email = "kyiv.organizer@uartfan.test",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Organizer123!"),
                    CreatedAt = DateTime.Now
                };

                _context.Users.Add(organizerUser);
                await _context.SaveChangesAsync();
            }

            var organizer = ritaOrganizer ?? await _context.Organizers.SingleOrDefaultAsync(o => o.UserID == organizerUser.UserID);
            if (organizer == null)
            {
                organizer = new Organizer
                {
                    UserID = organizerUser.UserID,
                    OrganizationID = organization.OrganizationID,
                    PositionTitle = "Curator"
                };

                _context.Organizers.Add(organizer);
                await _context.SaveChangesAsync();
            }

            var venueSpecs = new[]
            {
                new { Name = "UArtFan Kyiv Main Hall", Address = "12 Khreshchatyk Street", Lat = 50.4507, Lng = 30.5238, Image = "/images/exhibition1.png" },
                new { Name = "Podil Contemporary Space", Address = "8 Kontraktova Square", Lat = 50.4650, Lng = 30.5150, Image = "/images/exhibition2.png" },
                new { Name = "Pechersk Art Rooms", Address = "24 Lavrska Street", Lat = 50.4340, Lng = 30.5570, Image = "/images/exhibition3.png" },
                new { Name = "Golden Gate Gallery", Address = "10 Yaroslaviv Val Street", Lat = 50.4489, Lng = 30.5133, Image = "/images/exhibition4.png" }
            };

            var venues = new List<Venue>();
            foreach (var spec in venueSpecs)
            {
                var venue = await _context.Venues.SingleOrDefaultAsync(v => v.Name == spec.Name);
                if (venue == null)
                {
                    venue = new Venue
                    {
                        OrganizationID = organization.OrganizationID,
                        Name = spec.Name,
                        City = "Kyiv",
                        Address = spec.Address,
                        Latitude = spec.Lat,
                        Longitude = spec.Lng,
                        ImageUrl = spec.Image,
                        Description = "Kyiv test venue with map coordinates."
                    };

                    _context.Venues.Add(venue);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    venue.OrganizationID = organization.OrganizationID;
                    venue.City = "Kyiv";
                    venue.Address = spec.Address;
                    venue.Latitude = spec.Lat;
                    venue.Longitude = spec.Lng;
                    venue.ImageUrl = spec.Image;
                }

                venues.Add(venue);
            }

            var samples = new[]
            {
                new { Title = "Kharkiv Art Centre Prize 2025", Venue = venues[0], Start = new DateTime(2026, 5, 10, 10, 0, 0), End = new DateTime(2026, 6, 10, 19, 0, 0), Price = 200m, Image = "/images/exhibition1.png", Description = "A Kyiv test listing for checking cards, recommendations, filters, and map markers.", Tags = new[] { "Contemporary Art", "Young Artists", "Painting", "Figurative", "Surrealist" } },
                new { Title = "Kyiv Photography Now", Venue = venues[1], Start = new DateTime(2026, 5, 18, 11, 0, 0), End = new DateTime(2026, 6, 20, 20, 0, 0), Price = 0m, Image = "/images/exhibition2.png", Description = "Free photography exhibition focused on everyday Ukrainian city life.", Tags = new[] { "Photography", "Contemporary Art", "Ukrainian Heritage", "Pop Art", "Figurative" } },
                new { Title = "Digital Echoes of Ukraine", Venue = venues[2], Start = new DateTime(2026, 5, 24, 12, 0, 0), End = new DateTime(2026, 7, 4, 19, 0, 0), Price = 260m, Image = "/images/exhibition3.png", Description = "Digital installations and interactive works from emerging artists.", Tags = new[] { "Digital Art", "Installations", "Young Artists", "Geometric", "Minimalist" } },
                new { Title = "Sculpture in Motion", Venue = venues[3], Start = new DateTime(2026, 6, 1, 10, 0, 0), End = new DateTime(2026, 7, 15, 18, 0, 0), Price = 0m, Image = "/images/exhibition4.png", Description = "Free sculpture and performance showcase near the city centre.", Tags = new[] { "Sculpture", "Performance", "Street Art", "Abstract", "Expressionist" } }
            };

            foreach (var sample in samples)
            {
                var eventItem = await _context.Events
                    .Include(e => e.EventTags)
                    .SingleOrDefaultAsync(e => e.Title == sample.Title);

                if (eventItem == null)
                {
                    eventItem = new Event
                    {
                        OrganizerID = organizer.OrganizerID,
                        VenueID = sample.Venue.VenueID,
                        City = "Kyiv",
                        Title = sample.Title,
                        StartDate = sample.Start,
                        EndDate = sample.End,
                        Price = sample.Price,
                        ImageUrl = sample.Image,
                        Description = sample.Description,
                        CreatedAt = DateTime.Now
                    };

                    _context.Events.Add(eventItem);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    eventItem.OrganizerID = organizer.OrganizerID;
                    eventItem.VenueID = sample.Venue.VenueID;
                    eventItem.City = "Kyiv";
                    eventItem.StartDate = sample.Start;
                    eventItem.EndDate = sample.End;
                    eventItem.Price = sample.Price;
                    eventItem.ImageUrl = sample.Image;
                    eventItem.Description = sample.Description;
                }

                await EnsureEventTags(eventItem.EventID, sample.Tags);
            }

            await _context.SaveChangesAsync();
        }

        private async Task EnsureEventTags(int eventId, string[] tagNames)
        {
            foreach (var tagName in tagNames)
            {
                var tag = await _context.Tags.SingleOrDefaultAsync(t => t.TagName == tagName);
                if (tag == null)
                {
                    tag = new Tag { TagName = tagName };
                    _context.Tags.Add(tag);
                    await _context.SaveChangesAsync();
                }

                var exists = await _context.EventTags.AnyAsync(et => et.EventID == eventId && et.TagID == tag.TagID);
                if (!exists)
                {
                    _context.EventTags.Add(new EventTag { EventID = eventId, TagID = tag.TagID });
                }
            }
        }

        private async Task EnsureSampleArticles()
        {
            var writerRole = await _context.Roles.SingleOrDefaultAsync(r => r.RoleName == "Writer");
            if (writerRole == null)
            {
                return;
            }

            var ritaWriter = await EnsureWriterProfile(
                "writerkruhlik@gmail.com",
                "writer_kruhlik",
                "Writer Kruhlik",
                writerRole);
            var editorialWriter = await EnsureWriterProfile(
                "uart.writer@uartfan.test",
                "u_art_writer",
                "UArt Writer",
                writerRole);
            var cityWriter = await EnsureWriterProfile(
                "city.notes@uartfan.test",
                "city_notes",
                "City Notes",
                writerRole);
            var digitalWriter = await EnsureWriterProfile(
                "digital.editor@uartfan.test",
                "digital_editor",
                "Digital Editor",
                writerRole);

            var samples = new[]
            {
                new
                {
                    Writer = ritaWriter,
                    EventTitle = "Kharkiv Art Centre Prize 2025",
                    Title = "Why Young Ukrainian Art Matters",
                    Image = "/images/exhibition1.png",
                    PublishedAt = new DateTime(2026, 5, 15, 9, 0, 0),
                    Text = "This article discusses the importance of supporting young Ukrainian artists and contemporary culture. Across galleries, pop-up spaces, and independent studios, new voices are shaping how the country remembers, experiments, and imagines its future.",
                    Tags = new[] { "Contemporary Art", "Young Artists", "Ukrainian Heritage" }
                },
                new
                {
                    Writer = cityWriter,
                    EventTitle = "Kyiv Photography Now",
                    Title = "Kyiv Galleries Are Turning Exhibitions Into Meeting Places",
                    Image = "/images/exhibition2.png",
                    PublishedAt = new DateTime(2026, 5, 16, 11, 30, 0),
                    Text = "A new wave of Kyiv exhibitions treats the gallery as a civic room rather than a silent container. Visitors come for photography, installation, and painting, but often stay for conversations, small lectures, and artist-led walks.",
                    Tags = new[] { "Photography", "Installations", "Contemporary Art" }
                },
                new
                {
                    Writer = digitalWriter,
                    EventTitle = "Digital Echoes of Ukraine",
                    Title = "Digital Art Finds Its Ukrainian Accent",
                    Image = "/images/exhibition3.png",
                    PublishedAt = new DateTime(2026, 5, 17, 10, 15, 0),
                    Text = "Digital art in Ukraine is moving beyond screens as artists mix code, archival memory, sound, and public space. The strongest projects feel both technical and deeply human, using interaction to make visitors part of the work.",
                    Tags = new[] { "Digital Art", "Geometric", "Minimalist" }
                },
                new
                {
                    Writer = editorialWriter,
                    EventTitle = "Sculpture in Motion",
                    Title = "How Sculpture Changes When It Starts Moving",
                    Image = "/images/exhibition4.png",
                    PublishedAt = new DateTime(2026, 5, 17, 14, 45, 0),
                    Text = "Performance and sculpture increasingly overlap in contemporary exhibitions. Instead of treating sculpture as a fixed object, artists use bodies, shadows, and temporary structures to create works that unfold over time.",
                    Tags = new[] { "Sculpture", "Performance", "Expressionist" }
                }
            };

            foreach (var sample in samples)
            {
                var article = await _context.Articles
                    .Include(a => a.ArticleTags)
                    .SingleOrDefaultAsync(a => a.Title == sample.Title);

                if (article == null)
                {
                    article = new Article
                    {
                        WriterID = sample.Writer.WriterID,
                        Title = sample.Title,
                        ImageUrl = sample.Image,
                        ArticleText = sample.Text,
                        PublishedAt = sample.PublishedAt
                    };

                    _context.Articles.Add(article);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    article.WriterID = sample.Writer.WriterID;
                    article.ImageUrl = sample.Image;
                    article.ArticleText = sample.Text;
                    article.PublishedAt = sample.PublishedAt;
                }

                await LinkArticleToEventIfColumnExists(article, sample.EventTitle);

                await EnsureArticleTags(article.ArticleID, sample.Tags);
            }

            await _context.SaveChangesAsync();
        }

        private async Task LinkArticleToEventIfColumnExists(Article article, string eventTitle)
        {
            try
            {
                var relatedEvent = await _context.Events.SingleOrDefaultAsync(e => e.Title == eventTitle);
                article.EventID = relatedEvent?.EventID;
            }
            catch (SqlException ex) when (ex.Number == 207)
            {
                _context.Entry(article).Property(a => a.EventID).IsModified = false;
            }
        }

        private async Task<Writer> EnsureWriterProfile(string email, string username, string penName, Role writerRole)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.UserProfile)
                .SingleOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                user = new User
                {
                    RoleID = writerRole.RoleID,
                    Username = username,
                    Email = email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Writer123!"),
                    CreatedAt = DateTime.Now,
                    UserProfile = new UserProfile
                    {
                        AvatarUrl = "/images/writer.png",
                        Bio = "UArtFan editorial writer"
                    }
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }
            else
            {
                if (!string.Equals(user.Role?.RoleName, "Administrator", StringComparison.OrdinalIgnoreCase))
                {
                    user.RoleID = writerRole.RoleID;
                }

                user.UserProfile ??= new UserProfile { UserID = user.UserID };
                if (string.IsNullOrWhiteSpace(user.UserProfile.AvatarUrl))
                {
                    user.UserProfile.AvatarUrl = "/images/writer.png";
                }
            }

            var writer = await _context.Writers.SingleOrDefaultAsync(w => w.UserID == user.UserID);
            var desiredPenName = email.Equals("writerkruhlik@gmail.com", StringComparison.OrdinalIgnoreCase)
                ? user.Username
                : penName;
            if (writer == null)
            {
                writer = new Writer
                {
                    UserID = user.UserID,
                    PenName = desiredPenName
                };

                _context.Writers.Add(writer);
                await _context.SaveChangesAsync();
            }
            else if (email.Equals("writerkruhlik@gmail.com", StringComparison.OrdinalIgnoreCase))
            {
                writer.PenName = desiredPenName;
            }
            else if (string.IsNullOrWhiteSpace(writer.PenName) || writer.PenName == "UArt Writer")
            {
                writer.PenName = desiredPenName;
            }

            return writer;
        }

        private async Task EnsureArticleTags(int articleId, string[] tagNames)
        {
            foreach (var tagName in tagNames)
            {
                var tag = await _context.Tags.SingleOrDefaultAsync(t => t.TagName == tagName);
                if (tag == null)
                {
                    tag = new Tag { TagName = tagName };
                    _context.Tags.Add(tag);
                    await _context.SaveChangesAsync();
                }

                var exists = await _context.ArticleTags.AnyAsync(at => at.ArticleID == articleId && at.TagID == tag.TagID);
                if (!exists)
                {
                    _context.ArticleTags.Add(new ArticleTag { ArticleID = articleId, TagID = tag.TagID });
                }
            }
        }

        private static string NormalizeCity(string? city)
        {
            if (string.IsNullOrWhiteSpace(city) || city.Equals("All cities", StringComparison.OrdinalIgnoreCase))
            {
                return "All cities";
            }

            var match = CityCoordinates.Keys.FirstOrDefault(knownCity => knownCity.Equals(city.Trim(), StringComparison.OrdinalIgnoreCase));
            return match ?? "All cities";
        }

        private static object GetCityCenter(string currentCity, List<MapMarkerViewModel> markers)
        {
            if (CityCoordinates.TryGetValue(currentCity, out var center))
            {
                return new { lat = center.Lat, lng = center.Lng, zoom = 12 };
            }

            var firstMarker = markers.FirstOrDefault();
            return firstMarker == null
                ? new { lat = 50.4501, lng = 30.5234, zoom = 5 }
                : new { lat = firstMarker.Lat, lng = firstMarker.Lng, zoom = 11 };
        }

        private static List<MapMarkerViewModel> BuildMapMarkers(List<UArtFan.Models.Event> events)
        {
            return events
                .Where(e => e.Venue != null)
                .GroupBy(e => e.Venue!.VenueID)
                .Select((group, index) =>
                {
                    var venue = group.First().Venue!;
                    var fallback = CityCoordinates.TryGetValue(venue.City, out var cityCenter)
                        ? cityCenter
                        : CityCoordinates["Kyiv"];
                    var lat = venue.Latitude ?? fallback.Lat + (index * 0.004);
                    var lng = venue.Longitude ?? fallback.Lng + (index * 0.004);
                    var address = $"{venue.Address}, {venue.City}".Trim(' ', ',');

                    return new MapMarkerViewModel
                    {
                        Lat = lat,
                        Lng = lng,
                        Name = venue.Organization?.Name ?? venue.Name,
                        Venue = venue.Name,
                        Address = address,
                        GoogleMapsUrl = "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(address),
                        Exhibitions = group
                            .OrderBy(e => e.StartDate)
                            .Select(e => new MapExhibitionLink
                            {
                                Title = e.Title,
                                Url = $"/Events/Details/{e.EventID}"
                            })
                            .ToList()
                    };
                })
                .ToList();
        }

        private class MapMarkerViewModel
        {
            public double Lat { get; set; }
            public double Lng { get; set; }
            public string Name { get; set; } = "";
            public string Venue { get; set; } = "";
            public string Address { get; set; } = "";
            public string GoogleMapsUrl { get; set; } = "";
            public List<MapExhibitionLink> Exhibitions { get; set; } = new();
        }

        private class MapExhibitionLink
        {
            public string Title { get; set; } = "";
            public string Url { get; set; } = "";
        }
    }
}
