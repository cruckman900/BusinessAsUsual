using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncPendingModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_CourseCompletions_CompletionId",
                table: "Assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_ContentBlocks_Quizzes_QuizId",
                table: "ContentBlocks");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseCompletions_QuizAttempts_FinalAssessmentAttemptId",
                table: "CourseCompletions");

            migrationBuilder.DropForeignKey(
                name: "FK_CoursePrerequisites_Courses_PrerequisiteCourseId",
                table: "CoursePrerequisites");

            migrationBuilder.DropForeignKey(
                name: "FK_Quizzes_Courses_CourseId",
                table: "Quizzes");

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                table: "LearningPaths",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT");

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_CourseCompletions_CompletionId",
                table: "Assignments",
                column: "CompletionId",
                principalTable: "CourseCompletions",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ContentBlocks_Quizzes_QuizId",
                table: "ContentBlocks",
                column: "QuizId",
                principalTable: "Quizzes",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CourseCompletions_QuizAttempts_FinalAssessmentAttemptId",
                table: "CourseCompletions",
                column: "FinalAssessmentAttemptId",
                principalTable: "QuizAttempts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CoursePrerequisites_Courses_PrerequisiteCourseId",
                table: "CoursePrerequisites",
                column: "PrerequisiteCourseId",
                principalTable: "Courses",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Quizzes_Courses_CourseId",
                table: "Quizzes",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_CourseCompletions_CompletionId",
                table: "Assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_ContentBlocks_Quizzes_QuizId",
                table: "ContentBlocks");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseCompletions_QuizAttempts_FinalAssessmentAttemptId",
                table: "CourseCompletions");

            migrationBuilder.DropForeignKey(
                name: "FK_CoursePrerequisites_Courses_PrerequisiteCourseId",
                table: "CoursePrerequisites");

            migrationBuilder.DropForeignKey(
                name: "FK_Quizzes_Courses_CourseId",
                table: "Quizzes");

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                table: "LearningPaths",
                type: "TEXT",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_CourseCompletions_CompletionId",
                table: "Assignments",
                column: "CompletionId",
                principalTable: "CourseCompletions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_ContentBlocks_Quizzes_QuizId",
                table: "ContentBlocks",
                column: "QuizId",
                principalTable: "Quizzes",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseCompletions_QuizAttempts_FinalAssessmentAttemptId",
                table: "CourseCompletions",
                column: "FinalAssessmentAttemptId",
                principalTable: "QuizAttempts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_CoursePrerequisites_Courses_PrerequisiteCourseId",
                table: "CoursePrerequisites",
                column: "PrerequisiteCourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Quizzes_Courses_CourseId",
                table: "Quizzes",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
