using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QpiqueApi.Migrations
{
    /// <inheritdoc />
    public partial class AddMetodoPagoVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MetodoPago",
                table: "Ventas",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Efectivo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MetodoPago",
                table: "Ventas");
        }
    }
}
