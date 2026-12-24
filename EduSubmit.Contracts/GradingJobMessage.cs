namespace EduSubmit.Contracts;

public sealed record GradingJobMessage(
    string SubmissionId,
    int AssignmentId,
    int StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt);
