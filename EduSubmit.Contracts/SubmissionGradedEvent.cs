namespace EduSubmit.Contracts;

public sealed record SubmissionGradedEvent(
    string SubmissionId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);
