using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ActiveDeviceReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_DeviceHash",
                table: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ActiveDevice",
                table: "Reviews",
                column: "DeviceHash",
                unique: true,
                filter: "\"DeletedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_ActiveDevice",
                table: "Reviews");

            // После повторной публикации старый индекс требует разные ключи даже у удалённых записей.
            migrationBuilder.Sql("""
                UPDATE "Reviews" SET "DeviceHash" = 'deleted-' || CAST("Id" AS TEXT)
                WHERE "DeletedAt" IS NOT NULL
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_DeviceHash",
                table: "Reviews",
                column: "DeviceHash",
                unique: true);
        }
    }
}
