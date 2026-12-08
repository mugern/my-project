using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPositiveAmountConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Vehicles_PriceKopecks_Positive",
                table: "Vehicles",
                sql: "\"PriceKopecks\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Sales_AmountKopecks_Positive",
                table: "Sales",
                sql: "\"AmountKopecks\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchaseRequests_AgreedPriceKopecks_Positive",
                table: "PurchaseRequests",
                sql: "\"AgreedPriceKopecks\" IS NULL OR \"AgreedPriceKopecks\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Vehicles_PriceKopecks_Positive",
                table: "Vehicles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Sales_AmountKopecks_Positive",
                table: "Sales");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchaseRequests_AgreedPriceKopecks_Positive",
                table: "PurchaseRequests");
        }
    }
}
