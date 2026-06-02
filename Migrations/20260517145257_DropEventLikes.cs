using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UArtFan.Migrations
{
    /// <inheritdoc />
    public partial class DropEventLikes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID('dbo.EventLikes', 'U') IS NOT NULL
                    DROP TABLE dbo.EventLikes;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID('dbo.EventLikes', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.EventLikes
                    (
                        UserID int NOT NULL,
                        EventID int NOT NULL,
                        LikedAt datetime2 NOT NULL,
                        CONSTRAINT PK_EventLikes PRIMARY KEY (UserID, EventID)
                    );
                END;

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EventLikes_EventID' AND object_id = OBJECT_ID('dbo.EventLikes'))
                    CREATE INDEX IX_EventLikes_EventID ON dbo.EventLikes(EventID);

                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_EventLikes_Events_EventID')
                    ALTER TABLE dbo.EventLikes
                    ADD CONSTRAINT FK_EventLikes_Events_EventID
                    FOREIGN KEY (EventID) REFERENCES dbo.Events(EventID);

                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_EventLikes_Users_UserID')
                    ALTER TABLE dbo.EventLikes
                    ADD CONSTRAINT FK_EventLikes_Users_UserID
                    FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID);
                """);
        }
    }
}
