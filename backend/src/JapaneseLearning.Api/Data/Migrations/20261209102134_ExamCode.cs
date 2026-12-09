using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JapaneseLearning.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExamCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Exams",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Number",
                table: "Exams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Cấp mã cho đề có sẵn: số thứ tự theo từng cấp độ, theo thứ tự tạo.
            migrationBuilder.Sql("""
                UPDATE "Exams" e SET "Number" = n.rn, "Code" = e."Level" || '-' || lpad(n.rn::text, 4, '0')
                FROM (SELECT "Id", row_number() OVER (PARTITION BY "Level" ORDER BY "Id") AS rn FROM "Exams") n
                WHERE e."Id" = n."Id";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Exams_Code",
                table: "Exams",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Exams_Level_Number",
                table: "Exams",
                columns: new[] { "Level", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Exams_Code",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Exams_Level_Number",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "Number",
                table: "Exams");
        }
    }
}
