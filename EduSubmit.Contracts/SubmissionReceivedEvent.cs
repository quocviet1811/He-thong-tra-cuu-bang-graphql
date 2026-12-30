namespace EduSubmit.Contracts;

public sealed record SubmissionReceivedEvent(
    string SubmissionId,
    int AssignmentId,
    string StudentId,
    DateTimeOffset ReceivedAt);
