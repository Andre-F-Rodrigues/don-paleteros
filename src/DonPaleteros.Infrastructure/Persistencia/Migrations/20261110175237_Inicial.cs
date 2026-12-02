using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DonPaleteros.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "dias_producao",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    codigo_lote = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    aberto_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fechado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    itens_limpos = table.Column<string[]>(type: "text[]", nullable: false),
                    validade_produto_ano = table.Column<int>(type: "integer", nullable: false),
                    validade_produto_dia = table.Column<int>(type: "integer", nullable: true),
                    validade_produto_mes = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dias_producao", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "fornecedores",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fornecedores", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ingredientes",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    unidade = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ingredientes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "receitas",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    categoria = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ativa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_receitas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "leituras_temperatura",
                columns: table => new
                {
                    dia_producao_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    equipamento = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    celsius = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_leituras_temperatura", x => new { x.dia_producao_id, x.id });
                    table.ForeignKey(
                        name: "fk_leituras_temperatura_dias_producao_dia_producao_id",
                        column: x => x.dia_producao_id,
                        principalTable: "dias_producao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "produtos",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fornecedor_id = table.Column<long>(type: "bigint", nullable: false),
                    ingrediente_id = table.Column<long>(type: "bigint", nullable: false),
                    descricao = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_produtos", x => x.id);
                    table.ForeignKey(
                        name: "fk_produtos_fornecedores_fornecedor_id",
                        column: x => x.fornecedor_id,
                        principalTable: "fornecedores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_produtos_ingredientes_ingrediente_id",
                        column: x => x.ingrediente_id,
                        principalTable: "ingredientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "versoes_receita",
                columns: table => new
                {
                    numero = table.Column<int>(type: "integer", nullable: false),
                    receita_id = table.Column<long>(type: "bigint", nullable: false),
                    rendimento_por_receita = table.Column<int>(type: "integer", nullable: false),
                    pasteuriza = table.Column<bool>(type: "boolean", nullable: false),
                    ativa = table.Column<bool>(type: "boolean", nullable: false),
                    criada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_versoes_receita", x => new { x.receita_id, x.numero });
                    table.ForeignKey(
                        name: "fk_versoes_receita_receitas_receita_id",
                        column: x => x.receita_id,
                        principalTable: "receitas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lotes_materia_prima",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    produto_id = table.Column<long>(type: "bigint", nullable: false),
                    codigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    data_entrada = table.Column<DateOnly>(type: "date", nullable: false),
                    esgotado_em = table.Column<DateOnly>(type: "date", nullable: true),
                    validade_ano = table.Column<int>(type: "integer", nullable: false),
                    validade_dia = table.Column<int>(type: "integer", nullable: true),
                    validade_mes = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lotes_materia_prima", x => x.id);
                    table.ForeignKey(
                        name: "fk_lotes_materia_prima_produtos_produto_id",
                        column: x => x.produto_id,
                        principalTable: "produtos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "itens_versao_receita",
                columns: table => new
                {
                    versao_receita_receita_id = table.Column<long>(type: "bigint", nullable: false),
                    versao_receita_numero = table.Column<int>(type: "integer", nullable: false),
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ingrediente_id = table.Column<long>(type: "bigint", nullable: false),
                    quantidade = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: false),
                    etapa = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_itens_versao_receita", x => new { x.versao_receita_receita_id, x.versao_receita_numero, x.id });
                    table.ForeignKey(
                        name: "fk_itens_versao_receita_ingredientes_ingrediente_id",
                        column: x => x.ingrediente_id,
                        principalTable: "ingredientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_itens_versao_receita_versoes_receita_versao_receita_receita",
                        columns: x => new { x.versao_receita_receita_id, x.versao_receita_numero },
                        principalTable: "versoes_receita",
                        principalColumns: new[] { "receita_id", "numero" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_dias_producao_codigo_lote",
                table: "dias_producao",
                column: "codigo_lote");

            migrationBuilder.CreateIndex(
                name: "ix_dias_producao_data",
                table: "dias_producao",
                column: "data",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_fornecedores_nome",
                table: "fornecedores",
                column: "nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ingredientes_nome",
                table: "ingredientes",
                column: "nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_itens_versao_receita_ingrediente_id",
                table: "itens_versao_receita",
                column: "ingrediente_id");

            migrationBuilder.CreateIndex(
                name: "ix_lotes_materia_prima_produto_id_esgotado_em",
                table: "lotes_materia_prima",
                columns: new[] { "produto_id", "esgotado_em" });

            migrationBuilder.CreateIndex(
                name: "ix_produtos_fornecedor_id",
                table: "produtos",
                column: "fornecedor_id");

            migrationBuilder.CreateIndex(
                name: "ix_produtos_ingrediente_id",
                table: "produtos",
                column: "ingrediente_id");

            migrationBuilder.CreateIndex(
                name: "ix_receitas_nome",
                table: "receitas",
                column: "nome",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "itens_versao_receita");

            migrationBuilder.DropTable(
                name: "leituras_temperatura");

            migrationBuilder.DropTable(
                name: "lotes_materia_prima");

            migrationBuilder.DropTable(
                name: "versoes_receita");

            migrationBuilder.DropTable(
                name: "dias_producao");

            migrationBuilder.DropTable(
                name: "produtos");

            migrationBuilder.DropTable(
                name: "receitas");

            migrationBuilder.DropTable(
                name: "fornecedores");

            migrationBuilder.DropTable(
                name: "ingredientes");
        }
    }
}
