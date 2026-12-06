using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LibraryManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class RolesSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { "11893df4-8edc-49f4-8ec8-5ff2488caad8", "f3b2c5e4-1c5e-4b2b-8c5e-4b2c5e4b2c5", "Member", "MEMBER" },
                    { "7c030d16-cb7f-4d2b-bd50-cd5d93b241d2", "bb5740cf-f4ac-4248-90ea-45f48dc6855e", "Librarian", "LIBRARIAN" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "11893df4-8edc-49f4-8ec8-5ff2488caad8");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "7c030d16-cb7f-4d2b-bd50-cd5d93b241d2");
        }
    }
}
