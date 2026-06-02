// DB CONTEXT - EF Core entity sets and relationships
using Microsoft.EntityFrameworkCore;
using UArtFan.Models;

namespace UArtFan.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<UserProfile> UserProfiles { get; set; }

        public DbSet<Organization> Organizations { get; set; }
        public DbSet<Venue> Venues { get; set; }
        public DbSet<Organizer> Organizers { get; set; }
        public DbSet<Writer> Writers { get; set; }

        public DbSet<Event> Events { get; set; }
        public DbSet<Article> Articles { get; set; }

        public DbSet<Tag> Tags { get; set; }
        public DbSet<EventTag> EventTags { get; set; }
        public DbSet<ArticleTag> ArticleTags { get; set; }

        public DbSet<ArticleLike> ArticleLikes { get; set; }
        public DbSet<ArticleComment> ArticleComments { get; set; }

        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<ContentReport> ContentReports { get; set; }
        public DbSet<UserTagPreference> UserTagPreferences { get; set; }
        public DbSet<ArticleView> ArticleViews { get; set; }
        public DbSet<EventView> EventViews { get; set; }
        public DbSet<UserOnboarding> UserOnboardings { get; set; }
        public DbSet<UserHiddenEvent> UserHiddenEvents { get; set; }
        public DbSet<UserHiddenArticle> UserHiddenArticles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<EventTag>()
                .HasKey(et => new { et.EventID, et.TagID });

            modelBuilder.Entity<ArticleTag>()
                .HasKey(at => new { at.ArticleID, at.TagID });

            modelBuilder.Entity<ArticleLike>()
                .HasKey(al => new { al.UserID, al.ArticleID });

            modelBuilder.Entity<User>()
                .HasOne(u => u.UserProfile)
                .WithOne(up => up.User)
                .HasForeignKey<UserProfile>(up => up.UserID);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Organizer)
                .WithOne(o => o.User)
                .HasForeignKey<Organizer>(o => o.UserID);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Writer)
                .WithOne(w => w.User)
                .HasForeignKey<Writer>(w => w.UserID);
        modelBuilder.Entity<Event>()
    .Property(e => e.Price)
    .HasPrecision(10, 2);

modelBuilder.Entity<Ticket>()
    .Property(t => t.Price)
    .HasPrecision(10, 2);
    modelBuilder.Entity<Venue>()
    .HasOne(v => v.Organization)
    .WithMany(o => o.Venues)
    .HasForeignKey(v => v.OrganizationID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<Organizer>()
    .HasOne(o => o.Organization)
    .WithMany(org => org.Organizers)
    .HasForeignKey(o => o.OrganizationID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<Event>()
    .HasOne(e => e.Organizer)
    .WithMany(o => o.Events)
    .HasForeignKey(e => e.OrganizerID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<Event>()
    .HasOne(e => e.Venue)
    .WithMany(v => v.Events)
    .HasForeignKey(e => e.VenueID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<Ticket>()
    .HasOne(t => t.Event)
    .WithMany(e => e.Tickets)
    .HasForeignKey(t => t.EventID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<Ticket>()
    .HasOne(t => t.User)
    .WithMany(u => u.Tickets)
    .HasForeignKey(t => t.UserID)
    .OnDelete(DeleteBehavior.NoAction);
    modelBuilder.Entity<ArticleComment>()
    .HasOne(ac => ac.User)
    .WithMany(u => u.ArticleComments)
    .HasForeignKey(ac => ac.UserID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<ArticleComment>()
    .HasOne(ac => ac.Article)
    .WithMany(a => a.ArticleComments)
    .HasForeignKey(ac => ac.ArticleID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<ArticleLike>()
    .HasOne(al => al.User)
    .WithMany(u => u.ArticleLikes)
    .HasForeignKey(al => al.UserID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<ArticleLike>()
    .HasOne(al => al.Article)
    .WithMany(a => a.ArticleLikes)
    .HasForeignKey(al => al.ArticleID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<Article>()
    .HasOne(a => a.Event)
    .WithMany(e => e.Articles)
    .HasForeignKey(a => a.EventID)
    .OnDelete(DeleteBehavior.SetNull);

modelBuilder.Entity<ContentReport>()
    .HasOne(cr => cr.ReporterUser)
    .WithMany()
    .HasForeignKey(cr => cr.ReporterUserID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<ContentReport>()
    .HasOne(cr => cr.Article)
    .WithMany()
    .HasForeignKey(cr => cr.ArticleID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<ContentReport>()
    .HasOne(cr => cr.Event)
    .WithMany()
    .HasForeignKey(cr => cr.EventID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<UserTagPreference>()
    .HasKey(utp => new { utp.UserID, utp.TagID });

modelBuilder.Entity<UserTagPreference>()
    .HasOne(utp => utp.User)
    .WithMany(u => u.UserTagPreferences)
    .HasForeignKey(utp => utp.UserID)
    .OnDelete(DeleteBehavior.Cascade);

modelBuilder.Entity<UserTagPreference>()
    .HasOne(utp => utp.Tag)
    .WithMany(t => t.UserTagPreferences)
    .HasForeignKey(utp => utp.TagID)
    .OnDelete(DeleteBehavior.Cascade);

modelBuilder.Entity<UserOnboarding>()
    .HasKey(uo => uo.UserID);

modelBuilder.Entity<UserOnboarding>()
    .HasOne(uo => uo.User)
    .WithOne(u => u.UserOnboarding)
    .HasForeignKey<UserOnboarding>(uo => uo.UserID)
    .OnDelete(DeleteBehavior.Cascade);

modelBuilder.Entity<UserHiddenEvent>()
    .HasKey(uhe => new { uhe.UserID, uhe.EventID });

modelBuilder.Entity<UserHiddenArticle>()
    .HasKey(uha => new { uha.UserID, uha.ArticleID });

modelBuilder.Entity<UserHiddenEvent>()
    .HasOne(uhe => uhe.User)
    .WithMany()
    .HasForeignKey(uhe => uhe.UserID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<UserHiddenEvent>()
    .HasOne(uhe => uhe.Event)
    .WithMany()
    .HasForeignKey(uhe => uhe.EventID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<UserHiddenArticle>()
    .HasOne(uha => uha.User)
    .WithMany()
    .HasForeignKey(uha => uha.UserID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<UserHiddenArticle>()
    .HasOne(uha => uha.Article)
    .WithMany()
    .HasForeignKey(uha => uha.ArticleID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<ArticleView>()
    .HasOne(av => av.User)
    .WithMany()
    .HasForeignKey(av => av.UserID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<ArticleView>()
    .HasOne(av => av.Article)
    .WithMany()
    .HasForeignKey(av => av.ArticleID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<EventView>()
    .HasOne(ev => ev.User)
    .WithMany()
    .HasForeignKey(ev => ev.UserID)
    .OnDelete(DeleteBehavior.NoAction);

modelBuilder.Entity<EventView>()
    .HasOne(ev => ev.Event)
    .WithMany()
    .HasForeignKey(ev => ev.EventID)
    .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
