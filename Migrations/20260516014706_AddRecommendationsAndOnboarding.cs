using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UArtFan.Migrations
{
    /// <inheritdoc />
    public partial class AddRecommendationsAndOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ArticleViews",
                columns: table => new
                {
                    ArticleViewID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserID = table.Column<int>(type: "int", nullable: true),
                    ArticleID = table.Column<int>(type: "int", nullable: false),
                    ViewedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArticleViews", x => x.ArticleViewID);
                    table.ForeignKey(
                        name: "FK_ArticleViews_Articles_ArticleID",
                        column: x => x.ArticleID,
                        principalTable: "Articles",
                        principalColumn: "ArticleID");
                    table.ForeignKey(
                        name: "FK_ArticleViews_Users_UserID",
                        column: x => x.UserID,
                        principalTable: "Users",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "EventViews",
                columns: table => new
                {
                    EventViewID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserID = table.Column<int>(type: "int", nullable: true),
                    EventID = table.Column<int>(type: "int", nullable: false),
                    ViewedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventViews", x => x.EventViewID);
                    table.ForeignKey(
                        name: "FK_EventViews_Events_EventID",
                        column: x => x.EventID,
                        principalTable: "Events",
                        principalColumn: "EventID");
                    table.ForeignKey(
                        name: "FK_EventViews_Users_UserID",
                        column: x => x.UserID,
                        principalTable: "Users",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "UserHiddenArticles",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "int", nullable: false),
                    ArticleID = table.Column<int>(type: "int", nullable: false),
                    HiddenAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserHiddenArticles", x => new { x.UserID, x.ArticleID });
                    table.ForeignKey(
                        name: "FK_UserHiddenArticles_Articles_ArticleID",
                        column: x => x.ArticleID,
                        principalTable: "Articles",
                        principalColumn: "ArticleID");
                    table.ForeignKey(
                        name: "FK_UserHiddenArticles_Users_UserID",
                        column: x => x.UserID,
                        principalTable: "Users",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "UserHiddenEvents",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "int", nullable: false),
                    EventID = table.Column<int>(type: "int", nullable: false),
                    HiddenAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserHiddenEvents", x => new { x.UserID, x.EventID });
                    table.ForeignKey(
                        name: "FK_UserHiddenEvents_Events_EventID",
                        column: x => x.EventID,
                        principalTable: "Events",
                        principalColumn: "EventID");
                    table.ForeignKey(
                        name: "FK_UserHiddenEvents_Users_UserID",
                        column: x => x.UserID,
                        principalTable: "Users",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "UserOnboardings",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "int", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SkippedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserOnboardings", x => x.UserID);
                    table.ForeignKey(
                        name: "FK_UserOnboardings_Users_UserID",
                        column: x => x.UserID,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserTagPreferences",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "int", nullable: false),
                    TagID = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserTagPreferences", x => new { x.UserID, x.TagID });
                    table.ForeignKey(
                        name: "FK_UserTagPreferences_Tags_TagID",
                        column: x => x.TagID,
                        principalTable: "Tags",
                        principalColumn: "TagID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserTagPreferences_Users_UserID",
                        column: x => x.UserID,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArticleViews_ArticleID",
                table: "ArticleViews",
                column: "ArticleID");

            migrationBuilder.CreateIndex(
                name: "IX_ArticleViews_UserID",
                table: "ArticleViews",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "IX_EventViews_EventID",
                table: "EventViews",
                column: "EventID");

            migrationBuilder.CreateIndex(
                name: "IX_EventViews_UserID",
                table: "EventViews",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "IX_UserHiddenArticles_ArticleID",
                table: "UserHiddenArticles",
                column: "ArticleID");

            migrationBuilder.CreateIndex(
                name: "IX_UserHiddenEvents_EventID",
                table: "UserHiddenEvents",
                column: "EventID");

            migrationBuilder.CreateIndex(
                name: "IX_UserTagPreferences_TagID",
                table: "UserTagPreferences",
                column: "TagID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ArticleViews");

            migrationBuilder.DropTable(
                name: "EventViews");

            migrationBuilder.DropTable(
                name: "UserHiddenArticles");

            migrationBuilder.DropTable(
                name: "UserHiddenEvents");

            migrationBuilder.DropTable(
                name: "UserOnboardings");

            migrationBuilder.DropTable(
                name: "UserTagPreferences");
        }
    }
}
