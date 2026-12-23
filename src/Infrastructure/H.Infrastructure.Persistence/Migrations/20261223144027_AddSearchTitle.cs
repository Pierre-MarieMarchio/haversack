using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Haversack.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchTitle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PostgreSQL does not recompute a stored column when its function changes:
            // a migration that changes the function has to rewrite SearchTitle too.
            // The regex removes combining accents, then invisible characters.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION library.simplify_title(title text) RETURNS text
                    LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE
                    RETURN btrim(
                        replace(replace(replace(replace(
                            translate(
                                regexp_replace(
                                    lower(normalize(title, NFKD) COLLATE "pg_c_utf8"),
                                    '[\u0300-\u036F\u1AB0-\u1AFF\u1DC0-\u1DFF\u20D0-\u20FF\uFE20-\uFE2F'
                                    '\u00AD\u200B-\u200F\u202A-\u202E\u2060\u2066-\u2069\uFE00-\uFE0F\uFEFF]',
                                    '',
                                    'g'),
                                'øłđðħŧıς‘’',
                                'olddhtiσ'''''),
                            'œ', 'oe'), 'æ', 'ae'), 'ß', 'ss'), 'þ', 'th'))
                """);

            migrationBuilder.AddColumn<string>(
                name: "SearchTitle",
                schema: "library",
                table: "Documents",
                type: "text",
                nullable: false,
                computedColumnSql: "library.simplify_title(\"Title\")",
                stored: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SearchTitle",
                schema: "library",
                table: "Documents");

            migrationBuilder.Sql("DROP FUNCTION library.simplify_title(text)");
        }
    }
}
