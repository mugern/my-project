using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleSpecifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Drive",
                table: "Vehicles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "EngineDisplacementCc",
                table: "Vehicles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Powertrain",
                table: "Vehicles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Transmission",
                table: "Vehicles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_Drive",
                table: "Vehicles",
                column: "Drive");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_EngineDisplacementCc",
                table: "Vehicles",
                column: "EngineDisplacementCc");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_Powertrain",
                table: "Vehicles",
                column: "Powertrain");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_Transmission",
                table: "Vehicles",
                column: "Transmission");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Vehicles_Drive_Range",
                table: "Vehicles",
                sql: "\"Drive\" BETWEEN 0 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Vehicles_EngineDisplacementCc_Range",
                table: "Vehicles",
                sql: "\"EngineDisplacementCc\" IS NULL OR \"EngineDisplacementCc\" BETWEEN 50 AND 30000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Vehicles_Powertrain_Range",
                table: "Vehicles",
                sql: "\"Powertrain\" BETWEEN 0 AND 8");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Vehicles_Transmission_Range",
                table: "Vehicles",
                sql: "\"Transmission\" BETWEEN 0 AND 6");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Vehicles_Drive",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_EngineDisplacementCc",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_Powertrain",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_Transmission",
                table: "Vehicles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Vehicles_Drive_Range",
                table: "Vehicles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Vehicles_EngineDisplacementCc_Range",
                table: "Vehicles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Vehicles_Powertrain_Range",
                table: "Vehicles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Vehicles_Transmission_Range",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "Drive",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "EngineDisplacementCc",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "Powertrain",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "Transmission",
                table: "Vehicles");
        }
    }
}
