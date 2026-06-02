// APP STARTUP - configure services and request pipeline
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using UArtFan.Data;
using UArtFan.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSession();
builder.Services.AddScoped<RecommendationService>();

// Database connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options
        .UseSqlServer(
            builder.Configuration.GetConnectionString("DefaultConnection"),
            sqlOptions => sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
        .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await EnsureArticleEventLinkSchema(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{ 
    app.UseExceptionHandler("/Home/Error"); 
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static async Task EnsureArticleEventLinkSchema(AppDbContext db)
{
    const string sql = """
        IF COL_LENGTH('dbo.Articles', 'EventID') IS NULL
            ALTER TABLE dbo.Articles ADD EventID int NULL;

        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Articles_EventID' AND object_id = OBJECT_ID('dbo.Articles'))
            CREATE INDEX IX_Articles_EventID ON dbo.Articles(EventID);

        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Articles_Events_EventID')
            ALTER TABLE dbo.Articles
            ADD CONSTRAINT FK_Articles_Events_EventID
            FOREIGN KEY (EventID) REFERENCES dbo.Events(EventID)
            ON DELETE SET NULL;
        """;

    await db.Database.ExecuteSqlRawAsync(sql);
}
