using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UArtFan.Migrations
{
    /// <inheritdoc />
    public partial class EnsureContentReportsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID('dbo.ContentReports', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.ContentReports
                    (
                        ContentReportID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ContentReports PRIMARY KEY,
                        ReporterUserID int NOT NULL,
                        ArticleID int NULL,
                        EventID int NULL,
                        ContentType nvarchar(max) NOT NULL,
                        Category nvarchar(max) NOT NULL,
                        Reason nvarchar(max) NOT NULL,
                        Status nvarchar(max) NOT NULL,
                        CreatedAt datetime2 NOT NULL
                    );
                END;

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ContentReports_ArticleID' AND object_id = OBJECT_ID('dbo.ContentReports'))
                    CREATE INDEX IX_ContentReports_ArticleID ON dbo.ContentReports(ArticleID);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ContentReports_EventID' AND object_id = OBJECT_ID('dbo.ContentReports'))
                    CREATE INDEX IX_ContentReports_EventID ON dbo.ContentReports(EventID);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ContentReports_ReporterUserID' AND object_id = OBJECT_ID('dbo.ContentReports'))
                    CREATE INDEX IX_ContentReports_ReporterUserID ON dbo.ContentReports(ReporterUserID);

                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ContentReports_Articles_ArticleID')
                    ALTER TABLE dbo.ContentReports
                    ADD CONSTRAINT FK_ContentReports_Articles_ArticleID
                    FOREIGN KEY (ArticleID) REFERENCES dbo.Articles(ArticleID);

                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ContentReports_Events_EventID')
                    ALTER TABLE dbo.ContentReports
                    ADD CONSTRAINT FK_ContentReports_Events_EventID
                    FOREIGN KEY (EventID) REFERENCES dbo.Events(EventID);

                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ContentReports_Users_ReporterUserID')
                    ALTER TABLE dbo.ContentReports
                    ADD CONSTRAINT FK_ContentReports_Users_ReporterUserID
                    FOREIGN KEY (ReporterUserID) REFERENCES dbo.Users(UserID);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID('dbo.ContentReports', 'U') IS NOT NULL
                    DROP TABLE dbo.ContentReports;
                """);
        }
    }
}
