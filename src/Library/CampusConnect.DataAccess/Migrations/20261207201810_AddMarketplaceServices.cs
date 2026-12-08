using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketplaceServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "MarketplaceListings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Product");

            migrationBuilder.AddColumn<string>(
                name: "ServiceCategory",
                table: "MarketplaceListings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "MarketplaceListings");

            migrationBuilder.DropColumn(
                name: "ServiceCategory",
                table: "MarketplaceListings");
        }
    }
}
