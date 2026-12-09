using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FnBook.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBirthDateSharesAndNewsInteractions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "data_nascimento",
                table: "Usuario",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "compartilhamentos",
                table: "Noticia",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Interacao_Noticia",
                columns: table => new
                {
                    usuario_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    noticia_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    data = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Interacao_Noticia", x => new { x.usuario_id, x.noticia_id, x.tipo });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Interacao_Noticia");

            migrationBuilder.DropColumn(
                name: "data_nascimento",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "compartilhamentos",
                table: "Noticia");
        }
    }
}
