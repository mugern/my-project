using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkSalesToIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Older versions stored the user name in ManagerId. Preserve the sale history
            // by resolving it to the Identity key before adding the foreign key.
            migrationBuilder.Sql("""
                UPDATE "Sales" AS s
                SET "ManagerId" = u."Id"
                FROM "AspNetUsers" AS u
                WHERE s."ManagerId" = u."UserName"
                  AND NOT EXISTS (SELECT 1 FROM "AspNetUsers" AS existing WHERE existing."Id" = s."ManagerId");

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM "Sales" AS s
                        WHERE NOT EXISTS (SELECT 1 FROM "AspNetUsers" AS u WHERE u."Id" = s."ManagerId")
                    ) THEN
                        RAISE EXCEPTION 'Sales contain unknown managers. Map ManagerId to AspNetUsers.Id before applying this migration.';
                    END IF;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_ManagerId",
                table: "Sales",
                column: "ManagerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_AspNetUsers_ManagerId",
                table: "Sales",
                column: "ManagerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sales_AspNetUsers_ManagerId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Sales_ManagerId",
                table: "Sales");
        }
    }
}
