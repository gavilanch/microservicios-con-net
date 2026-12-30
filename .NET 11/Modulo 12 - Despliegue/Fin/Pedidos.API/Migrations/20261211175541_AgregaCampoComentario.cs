using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pedidos.API.Migrations;

/// <inheritdoc />
public partial class _20261211175541_AgregaCampoComentario : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Comentario",
            table: "Pedidos",
            type: "nvarchar(max)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Comentario",
            table: "Pedidos");
    }
}
