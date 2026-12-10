using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace JapaneseLearning.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSentenceSets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Sentences_Level_Difficulty",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "Difficulty",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "Sentences");

            migrationBuilder.AddColumn<string>(
                name: "Context",
                table: "Sentences",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContextMeaning",
                table: "Sentences",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Prefix",
                table: "Sentences",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SetId",
                table: "Sentences",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Star",
                table: "Sentences",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Suffix",
                table: "Sentences",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SentenceSets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Level = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Difficulty = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Source = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SentenceSets", x => x.Id);
                });

            // Câu đã có (từ trước khi chia bộ) tạm gán vào một bộ "LEGACY" để giữ khoá ngoại và lịch sử chơi.
            // Lần đồng bộ content kế tiếp sẽ chuyển chúng sang bộ thật (khớp theo Text) rồi xoá bộ tạm này.
            migrationBuilder.Sql("""
                INSERT INTO "SentenceSets" ("Code", "Level", "Kind", "Difficulty", "Title", "Source")
                SELECT 'LEGACY', 'N3', 'Pattern', 'Medium', 'Câu cũ chờ đồng bộ', ''
                WHERE EXISTS (SELECT 1 FROM "Sentences");
                UPDATE "Sentences" SET "SetId" = (SELECT "Id" FROM "SentenceSets" WHERE "Code" = 'LEGACY');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Sentences_SetId_Order",
                table: "Sentences",
                columns: new[] { "SetId", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_SentenceSets_Code",
                table: "SentenceSets",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SentenceSets_Level",
                table: "SentenceSets",
                column: "Level");

            migrationBuilder.AddForeignKey(
                name: "FK_Sentences_SentenceSets_SetId",
                table: "Sentences",
                column: "SetId",
                principalTable: "SentenceSets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sentences_SentenceSets_SetId",
                table: "Sentences");

            migrationBuilder.DropTable(
                name: "SentenceSets");

            migrationBuilder.DropIndex(
                name: "IX_Sentences_SetId_Order",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "Context",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "ContextMeaning",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "Prefix",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "SetId",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "Star",
                table: "Sentences");

            migrationBuilder.DropColumn(
                name: "Suffix",
                table: "Sentences");

            migrationBuilder.AddColumn<string>(
                name: "Difficulty",
                table: "Sentences",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "Sentences",
                type: "character varying(4)",
                maxLength: 4,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "Sentences",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Sentences_Level_Difficulty",
                table: "Sentences",
                columns: new[] { "Level", "Difficulty" });
        }
    }
}
