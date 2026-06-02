using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UArtFan.Migrations
{
    /// <inheritdoc />
    public partial class AddArticleEventLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.Articles', 'EventID') IS NULL
                    ALTER TABLE dbo.Articles ADD EventID int NULL;

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Articles_EventID' AND object_id = OBJECT_ID('dbo.Articles'))
                    CREATE INDEX IX_Articles_EventID ON dbo.Articles(EventID);

                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Articles_Events_EventID')
                    ALTER TABLE dbo.Articles
                    ADD CONSTRAINT FK_Articles_Events_EventID
                    FOREIGN KEY (EventID) REFERENCES dbo.Events(EventID)
                    ON DELETE SET NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Articles_Events_EventID')
                    ALTER TABLE dbo.Articles DROP CONSTRAINT FK_Articles_Events_EventID;

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Articles_EventID' AND object_id = OBJECT_ID('dbo.Articles'))
                    DROP INDEX IX_Articles_EventID ON dbo.Articles;

                IF COL_LENGTH('dbo.Articles', 'EventID') IS NOT NULL
                    ALTER TABLE dbo.Articles DROP COLUMN EventID;
                """);
        }
    }
}
