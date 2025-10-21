using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CazuelaChapina.Api.Migrations
{
    /// <inheritdoc />
    public partial class ProductInventoryLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductInventoryLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    InventoryItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitsPerSale = table.Column<decimal>(type: "numeric", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductInventoryLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductInventoryLinks_InventoryItems_InventoryItemId",
                        column: x => x.InventoryItemId,
                        principalTable: "InventoryItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductInventoryLinks_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Branches",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                column: "CreatedAt",
                value: new DateTime(2025, 10, 21, 3, 4, 42, 448, DateTimeKind.Utc).AddTicks(3174));

            migrationBuilder.CreateIndex(
                name: "IX_ProductInventoryLinks_InventoryItemId",
                table: "ProductInventoryLinks",
                column: "InventoryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductInventoryLinks_ProductId_InventoryItemId",
                table: "ProductInventoryLinks",
                columns: new[] { "ProductId", "InventoryItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductInventoryLinks");

            migrationBuilder.UpdateData(
                table: "Branches",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                column: "CreatedAt",
                value: new DateTime(2025, 10, 21, 2, 54, 44, 618, DateTimeKind.Utc).AddTicks(4433));
        }
    }
}
