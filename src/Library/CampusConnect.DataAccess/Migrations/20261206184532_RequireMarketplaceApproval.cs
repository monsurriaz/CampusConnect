using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RequireMarketplaceApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReviewNotes",
                table: "MarketplaceListings",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                table: "MarketplaceListings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewerUserId",
                table: "MarketplaceListings",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarketplaceListings_ReviewerUserId",
                table: "MarketplaceListings",
                column: "ReviewerUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_MarketplaceListings_AspNetUsers_ReviewerUserId",
                table: "MarketplaceListings",
                column: "ReviewerUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
                "UPDATE [MarketplaceListings] SET [Status] = N'PendingReview' WHERE [Status] = N'Available';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE [MarketplaceListings] SET [Status] = N'Available' WHERE [Status] = N'PendingReview';");

            migrationBuilder.DropForeignKey(
                name: "FK_MarketplaceListings_AspNetUsers_ReviewerUserId",
                table: "MarketplaceListings");

            migrationBuilder.DropIndex(
                name: "IX_MarketplaceListings_ReviewerUserId",
                table: "MarketplaceListings");

            migrationBuilder.DropColumn(
                name: "ReviewNotes",
                table: "MarketplaceListings");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "MarketplaceListings");

            migrationBuilder.DropColumn(
                name: "ReviewerUserId",
                table: "MarketplaceListings");
        }
    }
}
