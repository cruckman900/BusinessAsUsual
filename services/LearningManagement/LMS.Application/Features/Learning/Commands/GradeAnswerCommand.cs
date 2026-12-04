using LMS.Application.Common;
using LMS.Domain.Entities;

namespace LMS.Application.Features.Learning.Commands;

/// <summary>
/// Lets an instructor/admin manually grade a single answer within a quiz attempt -- currently
/// only needed for ShortAnswer questions that SubmitQuizAttemptCommandHandler couldn't auto-grade
/// (Answer.IsCorrect == null, QuizAttempt.Status == PendingManualGrading). Recalculates and
/// persists the owning attempt's score/status once applied.
/// </summary>
public class GradeAnswerCommand : ICommand<Result<QuizAttemptResult>>
{
    public Guid AttemptId { get; set; }
    public Guid AnswerId { get; set; }
    public bool IsCorrect { get; set; }
    public string GradedBy { get; set; } = string.Empty;
}
