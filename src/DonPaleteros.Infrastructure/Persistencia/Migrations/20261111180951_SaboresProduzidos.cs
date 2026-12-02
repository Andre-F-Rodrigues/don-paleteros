using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DonPaleteros.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class SaboresProduzidos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Editado à mão: o EF gera false e "" para as linhas que já existem. Um ingrediente
            // cadastrado antes desta migration exige lote e entra em receita, como o Criar faz;
            // e "" nem é um valor do enum, a leitura quebraria.
            migrationBuilder.AddColumn<bool>(
                name: "exige_lote",
                table: "ingredientes",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "tipo",
                table: "ingredientes",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Receita");

            migrationBuilder.CreateTable(
                name: "materiais_dia_producao",
                columns: table => new
                {
                    dia_producao_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ingrediente_id = table.Column<long>(type: "bigint", nullable: false),
                    lote_materia_prima_id = table.Column<long>(type: "bigint", nullable: true),
                    codigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    validade = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    fora_da_ordem_sugerida = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_materiais_dia_producao", x => new { x.dia_producao_id, x.id });
                    table.ForeignKey(
                        name: "fk_materiais_dia_producao_dias_producao_dia_producao_id",
                        column: x => x.dia_producao_id,
                        principalTable: "dias_producao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_materiais_dia_producao_ingredientes_ingrediente_id",
                        column: x => x.ingrediente_id,
                        principalTable: "ingredientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_materiais_dia_producao_lotes_materia_prima_lote_materia_pri",
                        column: x => x.lote_materia_prima_id,
                        principalTable: "lotes_materia_prima",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sabores_produzidos",
                columns: table => new
                {
                    numero = table.Column<int>(type: "integer", nullable: false),
                    dia_producao_id = table.Column<long>(type: "bigint", nullable: false),
                    receita_id = table.Column<long>(type: "bigint", nullable: false),
                    versao_receita = table.Column<int>(type: "integer", nullable: false),
                    nome_receita = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    pasteuriza = table.Column<bool>(type: "boolean", nullable: false),
                    quantidade_de_receitas = table.Column<int>(type: "integer", nullable: false),
                    rendimento_previsto = table.Column<int>(type: "integer", nullable: false),
                    pasteurizacao = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    motivo_sem_pasteurizacao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status_ph = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ph = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    justificativa_ph = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    quantidade_produzida = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    iniciado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    finalizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sabores_produzidos", x => new { x.dia_producao_id, x.numero });
                    table.ForeignKey(
                        name: "fk_sabores_produzidos_dias_producao_dia_producao_id",
                        column: x => x.dia_producao_id,
                        principalTable: "dias_producao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_sabores_produzidos_receitas_receita_id",
                        column: x => x.receita_id,
                        principalTable: "receitas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lotes_usados_sabor",
                columns: table => new
                {
                    sabor_produzido_dia_producao_id = table.Column<long>(type: "bigint", nullable: false),
                    sabor_produzido_numero = table.Column<int>(type: "integer", nullable: false),
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ingrediente_id = table.Column<long>(type: "bigint", nullable: false),
                    lote_materia_prima_id = table.Column<long>(type: "bigint", nullable: true),
                    codigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    validade = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    fora_da_ordem_sugerida = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lotes_usados_sabor", x => new { x.sabor_produzido_dia_producao_id, x.sabor_produzido_numero, x.id });
                    table.ForeignKey(
                        name: "fk_lotes_usados_sabor_ingredientes_ingrediente_id",
                        column: x => x.ingrediente_id,
                        principalTable: "ingredientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lotes_usados_sabor_lotes_materia_prima_lote_materia_prima_id",
                        column: x => x.lote_materia_prima_id,
                        principalTable: "lotes_materia_prima",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lotes_usados_sabor_sabores_produzidos_sabor_produzido_dia_p",
                        columns: x => new { x.sabor_produzido_dia_producao_id, x.sabor_produzido_numero },
                        principalTable: "sabores_produzidos",
                        principalColumns: new[] { "dia_producao_id", "numero" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_lotes_usados_sabor_ingrediente_id",
                table: "lotes_usados_sabor",
                column: "ingrediente_id");

            migrationBuilder.CreateIndex(
                name: "ix_lotes_usados_sabor_lote_materia_prima_id",
                table: "lotes_usados_sabor",
                column: "lote_materia_prima_id");

            migrationBuilder.CreateIndex(
                name: "ix_materiais_dia_producao_ingrediente_id",
                table: "materiais_dia_producao",
                column: "ingrediente_id");

            migrationBuilder.CreateIndex(
                name: "ix_materiais_dia_producao_lote_materia_prima_id",
                table: "materiais_dia_producao",
                column: "lote_materia_prima_id");

            migrationBuilder.CreateIndex(
                name: "ix_sabores_produzidos_receita_id",
                table: "sabores_produzidos",
                column: "receita_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lotes_usados_sabor");

            migrationBuilder.DropTable(
                name: "materiais_dia_producao");

            migrationBuilder.DropTable(
                name: "sabores_produzidos");

            migrationBuilder.DropColumn(
                name: "exige_lote",
                table: "ingredientes");

            migrationBuilder.DropColumn(
                name: "tipo",
                table: "ingredientes");
        }
    }
}
