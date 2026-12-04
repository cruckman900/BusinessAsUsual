using LMS.Application.Common;
using LMS.Domain.Entities;
using LMS.Domain.Repositories;

namespace LMS.Application.Features.Learning.Commands;

public class SubmitQuizAttemptCommandHandler : ICommandHandler<SubmitQuizAttemptCommand, Result<QuizAttemptResult>>
{
    private readonly IQuizRepository _quizRepository;
    private readonly IQuizAttemptRepository _quizAttemptRepository;

    public SubmitQuizAttemptCommandHandler(
        IQuizRepository quizRepository,
        IQuizAttemptRepository quizAttemptRepository)
    {
        _quizRepository = quizRepository;
        _quizAttemptRepository = quizAttemptRepository;
    }

    public async Task<Result<QuizAttemptResult>> HandleAsync(
        SubmitQuizAttemptCommand command, 
        CancellationToken cancellationToken = default)
    {
        // Get the quiz with questions and options
        var quiz = await _quizRepository.GetWithQuestionsAsync(command.QuizId, cancellationToken);
        if (quiz == null)
        {
            return Result<QuizAttemptResult>.Fail("Quiz not found");
        }

        // Get previous attempts
        var previousAttempts = await _quizAttemptRepository.GetByEmployeeAndQuizAsync(
            command.EmployeeId, 
            command.QuizId, 
            cancellationToken);

        var attemptNumber = previousAttempts.Count() + 1;

        // Check if max attempts exceeded
        if (quiz.MaxAttempts > 0 && attemptNumber > quiz.MaxAttempts)
        {
            return Result<QuizAttemptResult>.Fail($"Maximum attempts ({quiz.MaxAttempts}) exceeded");
        }

        // Create the quiz attempt
        var attempt = new QuizAttempt
        {
            Id = Guid.NewGuid(),
            QuizId = command.QuizId,
            Quiz = quiz,
            EmployeeId = command.EmployeeId,
            AttemptNumber = attemptNumber,
            StartedAt = command.StartedAt,
            CompletedAt = command.CompletedAt,
            Status = QuizAttemptStatus.Completed,
            Answers = new List<Answer>(),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.EmployeeId
        };

        // Grade each answer
        int totalPoints = 0;
        int earnedPoints = 0;

        foreach (var question in quiz.Questions)
        {
            totalPoints += question.Points;

            if (!command.Answers.TryGetValue(question.Id, out var studentAnswer))
            {
                // Question not answered
                attempt.Answers.Add(new Answer
                {
                    Id = Guid.NewGuid(),
                    QuizAttemptId = attempt.Id,
                    QuestionId = question.Id,
                    Question = question,
                    IsCorrect = false,
                    PointsEarned = 0,
                    CreatedAt = DateTime.UtcNow
                });
                continue;
            }

            var answer = new Answer
            {
                Id = Guid.NewGuid(),
                QuizAttemptId = attempt.Id,
                QuestionId = question.Id,
                Question = question,
                SelectedOptionId = studentAnswer.SelectedOptionId,
                SelectedOptionIds = studentAnswer.SelectedOptionIds ?? new List<Guid>(),
                TextAnswer = studentAnswer.TextAnswer,
                CreatedAt = DateTime.UtcNow
            };

            // Grade based on question type
            if (question.Type == QuestionType.MultipleChoice || question.Type == QuestionType.TrueFalse)
            {
                var correctOption = question.Options.FirstOrDefault(o => o.IsCorrect);
                if (correctOption != null && answer.SelectedOptionId == correctOption.Id)
                {
                    answer.IsCorrect = true;
                    answer.PointsEarned = question.Points;
                    earnedPoints += question.Points;
                }
                else
                {
                    answer.IsCorrect = false;
                    answer.PointsEarned = 0;
                }
            }
            else if (question.Type == QuestionType.MultipleSelect)
            {
                var correctOptionIds = question.Options
                    .Where(o => o.IsCorrect)
                    .Select(o => o.Id)
                    .OrderBy(id => id)
                    .ToList();

                var selectedIds = answer.SelectedOptionIds
                    .OrderBy(id => id)
                    .ToList();

                if (correctOptionIds.SequenceEqual(selectedIds))
                {
                    answer.IsCorrect = true;
                    answer.PointsEarned = question.Points;
                    earnedPoints += question.Points;
                }
                else
                {
                    answer.IsCorrect = false;
                    answer.PointsEarned = 0;
                }
            }
            else if (question.Type == QuestionType.ShortAnswer)
            {
                // Short-answer questions have no dedicated "correct answer" field in the schema,
                // so we reuse Question.Options rows flagged IsCorrect as the set of acceptable
                // answer texts (course builders can add one or more accepted phrasings). Grading
                // is case-insensitive and trims surrounding whitespace. If it matches an accepted
                // answer we auto-grade it; otherwise we leave IsCorrect null (pending manual
                // review) rather than auto-failing, since free-text answers may still be correct
                // in ways the accepted-answers list didn't anticipate. An instructor/admin grades
                // it later via GradeAnswerCommandHandler, which recalculates the attempt's score.
                var acceptedAnswers = question.Options
                    .Where(o => o.IsCorrect)
                    .Select(o => o.OptionText?.Trim())
                    .Where(text => !string.IsNullOrWhiteSpace(text))
                    .ToList();

                var submittedText = answer.TextAnswer?.Trim();

                if (!string.IsNullOrWhiteSpace(submittedText) &&
                    acceptedAnswers.Any(a => string.Equals(a, submittedText, StringComparison.OrdinalIgnoreCase)))
                {
                    answer.IsCorrect = true;
                    answer.PointsEarned = question.Points;
                    earnedPoints += question.Points;
                }
                else if (string.IsNullOrWhiteSpace(submittedText))
                {
                    // No answer submitted at all -- definitively incorrect, not pending review.
                    answer.IsCorrect = false;
                    answer.PointsEarned = 0;
                }
                else
                {
                    // Answered, but didn't match an accepted phrasing -- needs manual review.
                    answer.IsCorrect = null;
                    answer.PointsEarned = 0;
                }
            }

            attempt.Answers.Add(answer);
        }

        // If any answer is still ungraded (IsCorrect == null), hold the attempt in
        // PendingManualGrading rather than Completed. Score/Passed are computed from only the
        // answers graded so far (pending answers contribute 0 toward both earned and total
        // points) and will be recalculated once GradeAnswerCommandHandler grades the rest.
        var hasPendingAnswers = attempt.Answers.Any(a => a.IsCorrect == null);
        var gradedTotalPoints = totalPoints - attempt.Answers
            .Where(a => a.IsCorrect == null)
            .Sum(a => a.Question.Points);

        attempt.TotalPoints = gradedTotalPoints;
        attempt.PointsEarned = earnedPoints;
        attempt.ScorePercentage = gradedTotalPoints > 0 ? (decimal)earnedPoints / gradedTotalPoints * 100 : 0;
        attempt.Passed = !hasPendingAnswers && attempt.ScorePercentage >= quiz.PassingScore;
        attempt.Status = hasPendingAnswers ? QuizAttemptStatus.PendingManualGrading : QuizAttemptStatus.Completed;

        // Save the attempt
        await _quizAttemptRepository.AddAsync(attempt, cancellationToken);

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
