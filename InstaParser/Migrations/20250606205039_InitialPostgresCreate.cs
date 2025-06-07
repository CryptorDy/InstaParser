using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace InstaParser.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgresCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InstagramUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    InputUrl = table.Column<string>(type: "text", nullable: false),
                    Username = table.Column<string>(type: "text", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: false),
                    FullName = table.Column<string>(type: "text", nullable: false),
                    Biography = table.Column<string>(type: "text", nullable: false),
                    ExternalUrl = table.Column<string>(type: "text", nullable: false),
                    ExternalUrlShimmed = table.Column<string>(type: "text", nullable: false),
                    FollowersCount = table.Column<long>(type: "bigint", nullable: false),
                    FollowsCount = table.Column<long>(type: "bigint", nullable: false),
                    HasChannel = table.Column<bool>(type: "boolean", nullable: false),
                    HighlightReelCount = table.Column<int>(type: "integer", nullable: false),
                    IsBusinessAccount = table.Column<bool>(type: "boolean", nullable: false),
                    JoinedRecently = table.Column<bool>(type: "boolean", nullable: false),
                    BusinessCategoryName = table.Column<string>(type: "text", nullable: false),
                    Private = table.Column<bool>(type: "boolean", nullable: false),
                    Verified = table.Column<bool>(type: "boolean", nullable: false),
                    ProfilePicUrl = table.Column<string>(type: "text", nullable: false),
                    ProfilePicUrlHD = table.Column<string>(type: "text", nullable: false),
                    IgtvVideoCount = table.Column<int>(type: "integer", nullable: false),
                    PostsCount = table.Column<int>(type: "integer", nullable: false),
                    Fbid = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstagramUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExternalUrls",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: false),
                    LinkType = table.Column<string>(type: "text", nullable: false),
                    InstagramUserId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalUrls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExternalUrls_InstagramUsers_InstagramUserId",
                        column: x => x.InstagramUserId,
                        principalTable: "InstagramUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstagramPosts",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false),
                    ShortCode = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Caption = table.Column<string>(type: "text", nullable: false),
                    CommentsCount = table.Column<int>(type: "integer", nullable: false),
                    CommentsDisabled = table.Column<bool>(type: "boolean", nullable: true),
                    DimensionsHeight = table.Column<int>(type: "integer", nullable: false),
                    DimensionsWidth = table.Column<int>(type: "integer", nullable: false),
                    DisplayUrl = table.Column<string>(type: "text", nullable: false),
                    LikesCount = table.Column<int>(type: "integer", nullable: false),
                    VideoDuration = table.Column<double>(type: "double precision", nullable: true),
                    VideoViewCount = table.Column<long>(type: "bigint", nullable: true),
                    Hashtags = table.Column<string>(type: "text", nullable: false),
                    Mentions = table.Column<string>(type: "text", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: false),
                    FirstComment = table.Column<string>(type: "text", nullable: false),
                    LatestComments = table.Column<string>(type: "text", nullable: false),
                    Images = table.Column<string>(type: "text", nullable: false),
                    VideoUrl = table.Column<string>(type: "text", nullable: false),
                    Alt = table.Column<string>(type: "text", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ChildPosts = table.Column<string>(type: "text", nullable: false),
                    LocationName = table.Column<string>(type: "text", nullable: false),
                    LocationId = table.Column<string>(type: "text", nullable: false),
                    OwnerUsername = table.Column<string>(type: "text", nullable: false),
                    OwnerId = table.Column<string>(type: "text", nullable: false),
                    ProductType = table.Column<string>(type: "text", nullable: false),
                    IsCommentsDisabled = table.Column<bool>(type: "boolean", nullable: true),
                    IsPinned = table.Column<bool>(type: "boolean", nullable: true),
                    InstagramUserId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstagramPosts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstagramPosts_InstagramUsers_InstagramUserId",
                        column: x => x.InstagramUserId,
                        principalTable: "InstagramUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RelatedProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "text", nullable: false),
                    InstagramUserId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RelatedProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RelatedProfiles_InstagramUsers_InstagramUserId",
                        column: x => x.InstagramUserId,
                        principalTable: "InstagramUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExternalUrls_InstagramUserId",
                table: "ExternalUrls",
                column: "InstagramUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InstagramPosts_InstagramUserId",
                table: "InstagramPosts",
                column: "InstagramUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RelatedProfiles_InstagramUserId",
                table: "RelatedProfiles",
                column: "InstagramUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExternalUrls");

            migrationBuilder.DropTable(
                name: "InstagramPosts");

            migrationBuilder.DropTable(
                name: "RelatedProfiles");

            migrationBuilder.DropTable(
                name: "InstagramUsers");
        }
    }
}
