using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EticaretMicroservice.Services.Order.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderFulfillmentStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FulfillmentStatus",
                schema: "ordering",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 1); // FulfillmentStatus.Baslamadi

            // Mevcut tamamlanmış siparişler teslim edilmiş sayılır: aylar önceki sipariş iptal edilip iade alınamasın
            migrationBuilder.Sql("UPDATE ordering.Orders SET FulfillmentStatus = 4 WHERE OrderStatus = 2");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FulfillmentStatus",
                schema: "ordering",
                table: "Orders");
        }
    }
}
