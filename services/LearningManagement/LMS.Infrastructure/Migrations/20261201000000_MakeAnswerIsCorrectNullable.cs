using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MakeAnswerIsCorrectNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Answer.IsCorrect becomes nullable: null now represents "not yet graded" (used by
            // ShortAnswer questions that couldn't be auto-matched against accepted answer text and
            // are awaiting manual grading via GradeAnswerCommandHandler). Existing rows already
            // have a definite true/false value and are preserved as-is.
            migrationBuilder.AlterColumn<bool>(
                name: "IsCorrect",
                table: "Answers",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Any still-ungraded (null) answers are treated as incorrect when downgrading.
            migrationBuilder.Sql("UPDATE Answers SET IsCorrect = 0 WHERE IsCorrect IS NULL;");

            migrationBuilder.AlterColumn<bool>(
                name: "IsCorrect",
                table: "Answers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
