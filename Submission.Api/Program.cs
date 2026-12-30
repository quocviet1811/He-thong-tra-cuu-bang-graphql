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
    SubmitAssignmentRequest request,
    GradingJobPublisher publisher,
    CancellationToken cancellationToken) =>
{
    if (request.AssignmentId <= 0 ||
        string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new
        {
            code = "INVALID_ARGUMENT",
            message = "AssignmentId, StudentId va AnswerText khong duoc de trong."
        });
    }

    var submissionId = Guid.NewGuid().ToString();
    var statusUrl = $"/api/submissions/{submissionId}";
    var receivedAt = DateTimeOffset.UtcNow;
    var message = new GradingJobMessage(
        submissionId,
        request.AssignmentId,
        request.StudentId,
        request.AnswerText,
        receivedAt);

    await publisher.PublishAsync(message, cancellationToken);
    await publisher.PublishReceivedAsync(
        new SubmissionReceivedEvent(
            submissionId,
            request.AssignmentId,
            request.StudentId,
            receivedAt),
        cancellationToken);
    submissionStatuses[submissionId] = "Processing";

    return Results.Accepted(statusUrl,
        new SubmissionAcceptedResponse(submissionId, "Processing", statusUrl));
});

app.MapGet("/api/submissions/{submissionId}", (string submissionId) =>
    submissionStatuses.TryGetValue(submissionId, out var status)
        ? Results.Ok(new { submissionId, status })
        : Results.NotFound());

app.Run();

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

    public async Task PublishReceivedAsync(
        SubmissionReceivedEvent submissionEvent,
        CancellationToken cancellationToken)
    {
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(submissionEvent);
        var properties = new BasicProperties
        {
            Persistent = true,
            Type = nameof(SubmissionReceivedEvent)
        };

        await channel.BasicPublishAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionReceivedRoutingKey,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }
}
