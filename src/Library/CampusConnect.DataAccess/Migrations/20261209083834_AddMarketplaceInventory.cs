using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketplaceInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "MarketplacePurchases",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "InventoryQuantity",
                table: "MarketplaceListings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TrackInventory",
                table: "MarketplaceListings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_MarketplacePurchases_Quantity",
                table: "MarketplacePurchases",
                sql: "[Quantity] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MarketplaceListings_InventoryQuantity",
                table: "MarketplaceListings",
                sql: "[InventoryQuantity] IS NULL OR [InventoryQuantity] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MarketplacePurchases_Quantity",
                table: "MarketplacePurchases");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MarketplaceListings_InventoryQuantity",
                table: "MarketplaceListings");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "MarketplacePurchases");

            migrationBuilder.DropColumn(
                name: "InventoryQuantity",
                table: "MarketplaceListings");

            migrationBuilder.DropColumn(
                name: "TrackInventory",
                table: "MarketplaceListings");
        }
    }
}
