using System.Net;
using Grpc.Core;
using Grpc.Net.Client;
using GrpcSubmission.Grading;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5100);
});

var channel = GrpcChannel.ForAddress("http://localhost:5101");
builder.Services.AddSingleton(channel);
builder.Services.AddSingleton(
    _ => new GradingService.GradingServiceClient(channel));

var app = builder.Build();

app.MapPost("/api/submissions", async (
    SubmissionRequest request,
    GradingService.GradingServiceClient gradingClient,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.SubmissionId) ||
        string.IsNullOrWhiteSpace(request.Content))
    {
        return Results.BadRequest(new
        {
            code = "INVALID_ARGUMENT",
            message = "SubmissionId va Content khong duoc de trong."
        });
    }

    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    using var linked = CancellationTokenSource.CreateLinkedTokenSource(
        cancellationToken,
        deadline.Token);

    var callOptions = new CallOptions(
        cancellationToken: linked.Token,
        deadline: DateTime.UtcNow.AddSeconds(5));

    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(
            new GradeSubmissionRequest
            {
                SubmissionId = request.SubmissionId,
                Content = request.Content
            },
            callOptions);

        return Results.Ok(new SubmissionResult(
            reply.SubmissionId,
            reply.Score,
            reply.Feedback));
    }
    catch (RpcException exception)
    {
        var (statusCode, code) = exception.StatusCode switch
        {
            StatusCode.InvalidArgument => (HttpStatusCode.BadRequest, "INVALID_ARGUMENT"),
            StatusCode.DeadlineExceeded => (HttpStatusCode.GatewayTimeout, "DEADLINE_EXCEEDED"),
            StatusCode.Unavailable => (HttpStatusCode.ServiceUnavailable, "UNAVAILABLE"),
            StatusCode.Cancelled => (HttpStatusCode.RequestTimeout, "CANCELLED"),
            _ => (HttpStatusCode.InternalServerError, "INTERNAL")
        };

        return Results.Json(
            new { code, message = exception.Status.Detail },
            statusCode: (int)statusCode);
    }
    catch (OperationCanceledException) when (deadline.IsCancellationRequested)
    {
        return Results.Json(
            new
            {
                code = "DEADLINE_EXCEEDED",
                message = "Dich vu cham bai khong phan hoi dung han."
            },
            statusCode: (int)HttpStatusCode.GatewayTimeout);
    }
});

app.MapGet("/", () => Results.Ok(new
{
    service = "Submission.Api",
    protocol = "REST",
    port = 5100,
    endpoint = "/api/submissions"
}));

app.Run();

public sealed record SubmissionRequest(string SubmissionId, string Content);
public sealed record SubmissionResult(string SubmissionId, int Score, string Feedback);
