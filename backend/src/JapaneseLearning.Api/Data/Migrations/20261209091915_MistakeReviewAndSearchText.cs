using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace JapaneseLearning.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MistakeReviewAndSearchText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SearchText",
                table: "Vocabularies",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "MistakeCount",
                table: "ExamAttempts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "MistakesResolvedAt",
                table: "ExamAttempts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RetryAnswers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AttemptId = table.Column<int>(type: "integer", nullable: false),
                    QuestionId = table.Column<int>(type: "integer", nullable: false),
                    SelectedOptionId = table.Column<int>(type: "integer", nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    AnsweredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetryAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetryAnswers_ExamAttempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "ExamAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RetryAnswers_QuestionOptions_SelectedOptionId",
                        column: x => x.SelectedOptionId,
                        principalTable: "QuestionOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RetryAnswers_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RetryAnswers_AttemptId_QuestionId",
                table: "RetryAnswers",
                columns: new[] { "AttemptId", "QuestionId" });

            migrationBuilder.CreateIndex(
                name: "IX_RetryAnswers_QuestionId",
                table: "RetryAnswers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_RetryAnswers_SelectedOptionId",
                table: "RetryAnswers",
                column: "SelectedOptionId");

            // Lượt đã nộp trước khi có tính năng sửa câu sai: tính lại số câu sai.
            migrationBuilder.Sql("""
                UPDATE "ExamAttempts"
                SET "MistakeCount" = "TotalQuestions" - "CorrectCount",
                    "MistakesResolvedAt" = CASE WHEN "TotalQuestions" = "CorrectCount" THEN "CompletedAt" END
                WHERE "CompletedAt" IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RetryAnswers");

            migrationBuilder.DropColumn(
                name: "SearchText",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "MistakeCount",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "MistakesResolvedAt",
                table: "ExamAttempts");
        }
    }
}
