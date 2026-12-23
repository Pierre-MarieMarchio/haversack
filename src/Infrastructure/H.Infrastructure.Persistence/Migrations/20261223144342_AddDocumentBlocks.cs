using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Haversack.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ContentFormat",
                schema: "library",
                table: "Documents",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "DocumentBlocks",
                schema: "library",
                columns: table => new
                {
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Content = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentBlocks", x => new { x.DocumentId, x.Order });
                    table.ForeignKey(
                        name: "FK_DocumentBlocks_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalSchema: "library",
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentBlocks",
                schema: "library");

            migrationBuilder.DropColumn(
                name: "ContentFormat",
                schema: "library",
                table: "Documents");
        }
    }
}
