using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DonPaleteros.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class NomeEAtivoDoUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ativo",
                table: "usuarios",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "nome",
                table: "usuarios",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            // Escrito à mão: quem já existia (o primeiro admin) não fica sem nome na tela.
            migrationBuilder.Sql("UPDATE usuarios SET nome = left(email, 100) WHERE nome = '' AND email IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ativo",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "nome",
                table: "usuarios");
        }
    }
}
