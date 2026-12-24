using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
var rabbitMqPort = builder.Configuration.GetValue<int?>("RabbitMQ:Port") ?? 5672;
var connectionFactory = new ConnectionFactory
{
    HostName = "localhost",
    Port = rabbitMqPort
};
await using var connection = await connectionFactory.CreateConnectionAsync();
builder.Services.AddSingleton<IConnection>(connection);
builder.Services.AddSingleton<GradingJobPublisher>();

var app = builder.Build();
var submissionStatuses = new ConcurrentDictionary<string, string>();

app.MapPost("/api/submissions", async (
    CreateSubmissionRequest request,
    GradingJobPublisher publisher,
    CancellationToken cancellationToken) =>
{
    var submissionId = Guid.NewGuid().ToString();
    var statusUrl = $"/api/submissions/{submissionId}";
    var message = new GradingJobMessage(
        submissionId,
        request.AssignmentId,
        request.StudentId,
        request.AnswerText,
        DateTimeOffset.UtcNow);

    await publisher.PublishAsync(message, cancellationToken);
    submissionStatuses[submissionId] = "Processing";

    return Results.Accepted(statusUrl, new
    {
        submissionId,
        status = "Processing",
        statusUrl
    });
});

app.MapGet("/api/submissions/{submissionId}", (string submissionId) =>
    submissionStatuses.TryGetValue(submissionId, out var status)
        ? Results.Ok(new { submissionId, status })
        : Results.NotFound());

app.Run();

public sealed record CreateSubmissionRequest(
    int AssignmentId,
    int StudentId,
    string AnswerText);

public sealed class GradingJobPublisher(IConnection connection)
{
    public async Task PublishAsync(
        GradingJobMessage message,
        CancellationToken cancellationToken)
    {
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        var properties = new BasicProperties { Persistent = true };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: MessagingNames.GradingQueue,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }
}
