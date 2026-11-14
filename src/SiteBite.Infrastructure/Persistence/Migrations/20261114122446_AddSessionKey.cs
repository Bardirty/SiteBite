using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SiteBite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SessionKey",
                table: "ShortLinks",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShortLinks_SessionKey",
                table: "ShortLinks",
                column: "SessionKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShortLinks_SessionKey",
                table: "ShortLinks");

            migrationBuilder.DropColumn(
                name: "SessionKey",
                table: "ShortLinks");
        }
    }
}
