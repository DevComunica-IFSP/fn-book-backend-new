using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FnBook.Infrastructure.SqlServerMigrations.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categoria",
                columns: table => new
                {
                    categoria_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categoria", x => x.categoria_id);
                });

            migrationBuilder.CreateTable(
                name: "Comentario",
                columns: table => new
                {
                    comentario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    noticia_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    comentario_pai_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    texto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    data = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comentario", x => x.comentario_id);
                });

            migrationBuilder.CreateTable(
                name: "Curtida_Comentario",
                columns: table => new
                {
                    usuario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    comentario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Curtida_Comentario", x => new { x.usuario_id, x.comentario_id });
                });

            migrationBuilder.CreateTable(
                name: "Curtida_Noticia",
                columns: table => new
                {
                    usuario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    noticia_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Curtida_Noticia", x => new { x.usuario_id, x.noticia_id });
                });

            migrationBuilder.CreateTable(
                name: "Noticia",
                columns: table => new
                {
                    noticia_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    titulo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    texto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    imagem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    categoria_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    hash_conteudo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    cadastrado_por = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    visualizacoes = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    verdadeiro_ia = table.Column<bool>(type: "bit", nullable: true),
                    justificativa = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    modelo_ia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    confianca_ia = table.Column<decimal>(type: "decimal(5,4)", nullable: true),
                    data_classificacao_ia = table.Column<DateTime>(type: "datetime2", nullable: true),
                    verdadeiro_final = table.Column<bool>(type: "bit", nullable: true),
                    verificado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    verificado_por = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    data_verificacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    embedding = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Noticia", x => x.noticia_id);
                });

            migrationBuilder.CreateTable(
                name: "Uf",
                columns: table => new
                {
                    uf_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    sigla = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uf", x => x.uf_id);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                columns: table => new
                {
                    usuario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nome_completo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    senha = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    foto_perfil = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    uf_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tipo_usuario = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    score_contribuidor = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    data_cadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    data_atualizacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.usuario_id);
                });

            migrationBuilder.CreateTable(
                name: "Fonte_Consultada",
                columns: table => new
                {
                    fonte_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    noticia_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    resumo = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fonte_Consultada", x => x.fonte_id);
                    table.ForeignKey(
                        name: "FK_Fonte_Consultada_Noticia_noticia_id",
                        column: x => x.noticia_id,
                        principalTable: "Noticia",
                        principalColumn: "noticia_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Noticia_Similar",
                columns: table => new
                {
                    noticia_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    noticia_similar_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    similaridade = table.Column<decimal>(type: "decimal(5,4)", nullable: false),
                    data = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Noticia_Similar", x => new { x.noticia_id, x.noticia_similar_id });
                    table.CheckConstraint("CK_Noticia_Similar_Distinct", "noticia_id <> noticia_similar_id");
                    table.ForeignKey(
                        name: "FK_Noticia_Similar_Noticia_noticia_id",
                        column: x => x.noticia_id,
                        principalTable: "Noticia",
                        principalColumn: "noticia_id");
                    table.ForeignKey(
                        name: "FK_Noticia_Similar_Noticia_noticia_similar_id",
                        column: x => x.noticia_similar_id,
                        principalTable: "Noticia",
                        principalColumn: "noticia_id");
                });

            migrationBuilder.CreateTable(
                name: "Denuncia_Comentario",
                columns: table => new
                {
                    denuncia_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    comentario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    data = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Denuncia_Comentario", x => x.denuncia_id);
                    table.ForeignKey(
                        name: "FK_Denuncia_Comentario_Comentario_comentario_id",
                        column: x => x.comentario_id,
                        principalTable: "Comentario",
                        principalColumn: "comentario_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Denuncia_Comentario_Usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "Usuario",
                        principalColumn: "usuario_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notificacao",
                columns: table => new
                {
                    notificacao_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    comentario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    quantidade = table.Column<int>(type: "int", nullable: false),
                    lida = table.Column<bool>(type: "bit", nullable: false),
                    data_atualizacao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificacao", x => x.notificacao_id);
                    table.ForeignKey(
                        name: "FK_Notificacao_Comentario_comentario_id",
                        column: x => x.comentario_id,
                        principalTable: "Comentario",
                        principalColumn: "comentario_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Notificacao_Usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "Usuario",
                        principalColumn: "usuario_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Origem",
                columns: table => new
                {
                    origem_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    noticia_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    uf_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    data = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Origem", x => x.origem_id);
                    table.ForeignKey(
                        name: "FK_Origem_Noticia_noticia_id",
                        column: x => x.noticia_id,
                        principalTable: "Noticia",
                        principalColumn: "noticia_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Origem_Uf_uf_id",
                        column: x => x.uf_id,
                        principalTable: "Uf",
                        principalColumn: "uf_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Origem_Usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "Usuario",
                        principalColumn: "usuario_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Denuncia_Comentario_comentario_id",
                table: "Denuncia_Comentario",
                column: "comentario_id");

            migrationBuilder.CreateIndex(
                name: "IX_Denuncia_Comentario_usuario_id",
                table: "Denuncia_Comentario",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_Fonte_Consultada_noticia_id",
                table: "Fonte_Consultada",
                column: "noticia_id");

            migrationBuilder.CreateIndex(
                name: "IX_Noticia_Similar_noticia_similar_id",
                table: "Noticia_Similar",
                column: "noticia_similar_id");

            migrationBuilder.CreateIndex(
                name: "IX_Notificacao_comentario_id",
                table: "Notificacao",
                column: "comentario_id");

            migrationBuilder.CreateIndex(
                name: "IX_Notificacao_usuario_id",
                table: "Notificacao",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_Origem_noticia_id",
                table: "Origem",
                column: "noticia_id");

            migrationBuilder.CreateIndex(
                name: "IX_Origem_uf_id",
                table: "Origem",
                column: "uf_id");

            migrationBuilder.CreateIndex(
                name: "IX_Origem_usuario_id",
                table: "Origem",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_Uf_sigla",
                table: "Uf",
                column: "sigla",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_email",
                table: "Usuario",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Categoria");

            migrationBuilder.DropTable(
                name: "Curtida_Comentario");

            migrationBuilder.DropTable(
                name: "Curtida_Noticia");

            migrationBuilder.DropTable(
                name: "Denuncia_Comentario");

            migrationBuilder.DropTable(
                name: "Fonte_Consultada");

            migrationBuilder.DropTable(
                name: "Noticia_Similar");

            migrationBuilder.DropTable(
                name: "Notificacao");

            migrationBuilder.DropTable(
                name: "Origem");

            migrationBuilder.DropTable(
                name: "Comentario");

            migrationBuilder.DropTable(
                name: "Noticia");

            migrationBuilder.DropTable(
                name: "Uf");

            migrationBuilder.DropTable(
                name: "Usuario");
        }
    }
}
