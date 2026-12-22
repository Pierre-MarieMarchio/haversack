using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Haversack.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSpaceListOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Spaces_OwnerId",
                schema: "spaces",
                table: "Spaces");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastChangedAt",
                schema: "spaces",
                table: "Spaces",
                type: "timestamp with time zone",
                nullable: false,
                computedColumnSql: "COALESCE(\"LastModifiedAt\", \"CreatedAt\")",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Spaces_OwnerId_LastChangedAt_Id",
                schema: "spaces",
                table: "Spaces",
                columns: new[] { "OwnerId", "LastChangedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Spaces_OwnerId_LastChangedAt_Id",
                schema: "spaces",
                table: "Spaces");

            migrationBuilder.DropColumn(
                name: "LastChangedAt",
                schema: "spaces",
                table: "Spaces");

            migrationBuilder.CreateIndex(
                name: "IX_Spaces_OwnerId",
                schema: "spaces",
                table: "Spaces",
                column: "OwnerId");
        }
    }
}
