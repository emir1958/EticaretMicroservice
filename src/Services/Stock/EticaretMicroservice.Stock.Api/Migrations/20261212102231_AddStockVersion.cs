using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EticaretMicroservice.Stock.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddStockVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "ProductStocks",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.UpdateData(
                table: "ProductStocks",
                keyColumn: "Id",
                keyValue: 1,
                column: "Version",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "ProductStocks",
                keyColumn: "Id",
                keyValue: 2,
                column: "Version",
                value: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "ProductStocks");
        }
    }
}
