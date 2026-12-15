using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pedidos.API.Migrations;

/// <inheritdoc />
public partial class _20261130165020_Inicial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Pedidos",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                Estado = table.Column<int>(type: "int", nullable: false),
                Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Pedidos", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "DetallesPedidos",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ProductoId = table.Column<int>(type: "int", nullable: false),
                PedidoId = table.Column<int>(type: "int", nullable: false),
                NombreProducto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Cantidad = table.Column<int>(type: "int", nullable: false),
                PrecioUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DetallesPedidos", x => x.Id);
                table.ForeignKey(
                    name: "FK_DetallesPedidos_Pedidos_PedidoId",
                    column: x => x.PedidoId,
                    principalTable: "Pedidos",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DetallesPedidos_PedidoId",
            table: "DetallesPedidos",
            column: "PedidoId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DetallesPedidos");

        migrationBuilder.DropTable(
            name: "Pedidos");
    }
}
