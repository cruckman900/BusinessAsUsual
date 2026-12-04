using LMS.Application.Common;
using LMS.Domain.Entities;
using LMS.Domain.Repositories;

namespace LMS.Application.Features.Learning.Commands;

/// <summary>
/// Applies a manual grade to one answer within an attempt (see GradeAnswerCommand), then
/// recalculates the attempt's TotalPoints/PointsEarned/ScorePercentage/Passed/Status exactly as
/// SubmitQuizAttemptCommandHandler would have, so there remains a single scoring algorithm shared
/// by both the automatic and manual grading paths.
/// </summary>
public class GradeAnswerCommandHandler : ICommandHandler<GradeAnswerCommand, Result<QuizAttemptResult>>
{
    private readonly IQuizAttemptRepository _quizAttemptRepository;

    public GradeAnswerCommandHandler(IQuizAttemptRepository quizAttemptRepository)
    {
        _quizAttemptRepository = quizAttemptRepository;
    }

    public async Task<Result<QuizAttemptResult>> HandleAsync(
        GradeAnswerCommand command,
        CancellationToken cancellationToken = default)
    {
        var attempt = await _quizAttemptRepository.GetWithAnswersAsync(command.AttemptId, cancellationToken);
        if (attempt == null)
        {
            return Result<QuizAttemptResult>.Fail("Quiz attempt not found");
        }

        var answer = attempt.Answers.FirstOrDefault(a => a.Id == command.AnswerId);
        if (answer == null)
        {
            return Result<QuizAttemptResult>.Fail("Answer not found on this attempt");
        }

        if (answer.Question.Type != QuestionType.ShortAnswer)
        {
            return Result<QuizAttemptResult>.Fail("Only ShortAnswer questions support manual grading");
        }

        answer.IsCorrect = command.IsCorrect;
        answer.PointsEarned = command.IsCorrect ? answer.Question.Points : 0;

        // Recalculate the attempt the same way SubmitQuizAttemptCommandHandler does: pending
        // (ungraded) answers still contribute 0 to both earned and total points until graded.
        var hasPendingAnswers = attempt.Answers.Any(a => a.IsCorrect == null);
        var gradedTotalPoints = attempt.Answers
            .Where(a => a.IsCorrect != null || a.Id == answer.Id)
            .Sum(a => a.Question.Points);
        var earnedPoints = attempt.Answers.Sum(a => a.PointsEarned);

        attempt.TotalPoints = gradedTotalPoints;
        attempt.PointsEarned = earnedPoints;
        attempt.ScorePercentage = gradedTotalPoints > 0 ? (decimal)earnedPoints / gradedTotalPoints * 100 : 0;
        attempt.Status = hasPendingAnswers ? QuizAttemptStatus.PendingManualGrading : QuizAttemptStatus.Completed;
        attempt.Passed = !hasPendingAnswers && attempt.ScorePercentage >= attempt.Quiz.PassingScore;
        attempt.UpdatedAt = DateTime.UtcNow;
        attempt.UpdatedBy = command.GradedBy;

        await _quizAttemptRepository.UpdateAsync(attempt, cancellationToken);

        var result = new QuizAttemptResult
        {
            AttemptId = attempt.Id,
            AttemptNumber = attempt.AttemptNumber,
            TotalPoints = attempt.TotalPoints,
            PointsEarned = attempt.PointsEarned,
            ScorePercentage = attempt.ScorePercentage,
            Passed = attempt.Passed,
            Attempt = attempt
        };

        return Result<QuizAttemptResult>.Ok(result);
    }
}
