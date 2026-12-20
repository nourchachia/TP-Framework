using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AspCoreFirstApp.Migrations.Catalog
{
    /// <inheritdoc />
    public partial class FixMovieGenres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 1,
                column: "GenreId",
                value: new Guid("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"));

            migrationBuilder.UpdateData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 2,
                column: "GenreId",
                value: new Guid("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 1,
                column: "GenreId",
                value: new Guid("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"));

            migrationBuilder.UpdateData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 2,
                column: "GenreId",
                value: new Guid("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"));
        }
    }
}
