namespace EduSubmit.Contracts;

public sealed record GradingJobMessage(
    string SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt);
