using System.Net;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var submissionApiUrl = args.Length > 0
    ? args[0].TrimEnd('/')
    : "http://localhost:5200";
var notificationApiUrl = args.Length > 1
    ? args[1].TrimEnd('/')
    : "http://localhost:5300";

using var submissionHttp = new HttpClient
{
    BaseAddress = new Uri(submissionApiUrl)
};
await using var connection = new HubConnectionBuilder()
    .WithUrl($"{notificationApiUrl}/hubs/submissions")
    .WithAutomaticReconnect()
    .Build();

var gradedNotification = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
connection.On<SubmissionNotification>("SubmissionGraded", notification =>
{
    Console.WriteLine(
        $"SignalR: submission {notification.SubmissionId} da cham xong, score={notification.Score}");
    gradedNotification.TrySetResult();
});

await connection.StartAsync();
Console.WriteLine("Da ket noi Notification.Api qua SignalR.");

var createResponse = await submissionHttp.PostAsJsonAsync(
    "/api/submissions",
    new SubmitAssignmentRequest(
        AssignmentId: 1,
        StudentId: "SV001",
        AnswerText: "Pub/sub giup worker phat su kien va nhieu dich vu co the phan ung doc lap."));

if (createResponse.StatusCode != HttpStatusCode.Accepted)
{
    Console.WriteLine($"Khong tao duoc submission: {(int)createResponse.StatusCode}");
    return;
}

var accepted =
    await createResponse.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>();
if (accepted is null)
{
    Console.WriteLine("Khong doc duoc phan hoi tu Submission.Api.");
    return;
}

Console.WriteLine(
    $"Submission.Api tra ve: {accepted.SubmissionId} - {accepted.Status}");
await connection.InvokeAsync("WatchSubmission", accepted.SubmissionId);
Console.WriteLine("Dang cho event SubmissionGraded qua Notification.Api...");

var completed = await Task.WhenAny(
    gradedNotification.Task,
    Task.Delay(TimeSpan.FromSeconds(15)));
if (completed != gradedNotification.Task)
{
    Console.WriteLine("Qua thoi gian cho event SubmissionGraded.");
}

public sealed record SubmissionNotification(
    string SubmissionId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);
