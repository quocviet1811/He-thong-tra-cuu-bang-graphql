namespace EduSubmit.Contracts;

public sealed record SubmitAssignmentRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText);

public sealed record SubmissionAcceptedResponse(
    string SubmissionId,
    string Status,
    string StatusUrl);

public sealed record SubmissionStatusResponse(
    string SubmissionId,
    string Status);
