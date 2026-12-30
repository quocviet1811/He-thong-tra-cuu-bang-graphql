using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHostedService<AnalyticsSubscriber>();

var app = builder.Build();
app.MapGet("/", () => Results.Ok(new
{
    service = "Analytics.Api",
    status = "running"
}));
app.Run();

public sealed class AnalyticsSubscriber(
    ILogger<AnalyticsSubscriber> logger,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var rabbitMqPort = configuration.GetValue<int?>("RabbitMQ:Port") ?? 5672;
        var factory = new ConnectionFactory
        {
            HostName = "localhost",
            Port = rabbitMqPort
        };
        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);
        await using var channel =
            await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            queue: MessagingNames.AnalyticsQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);
        await channel.QueueBindAsync(
            queue: MessagingNames.AnalyticsQueue,
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionReceivedRoutingKey,
            cancellationToken: stoppingToken);
        await channel.QueueBindAsync(
            queue: MessagingNames.AnalyticsQueue,
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionGradedRoutingKey,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
                if (eventArgs.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey)
                {
                    var received =
                        JsonSerializer.Deserialize<SubmissionReceivedEvent>(json);
                    if (received is null)
                        throw new JsonException("SubmissionReceivedEvent is invalid.");
                    logger.LogInformation(
                        "Analytics received SubmissionReceived: SubmissionId={SubmissionId}, StudentId={StudentId}, Time={Time}",
                        received.SubmissionId,
                        received.StudentId,
                        received.ReceivedAt);
                }
                else
                {
                    var graded =
                        JsonSerializer.Deserialize<SubmissionGradedEvent>(json);
                    if (graded is null)
                        throw new JsonException("SubmissionGradedEvent is invalid.");
                    logger.LogInformation(
                        "Analytics received SubmissionGraded: SubmissionId={SubmissionId}, StudentId={StudentId}, Score={Score}, Time={Time}",
                        graded.SubmissionId,
                        graded.StudentId,
                        graded.Score,
                        graded.GradedAt);
                }

                await channel.BasicAckAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Analytics failed to process event");
                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: MessagingNames.AnalyticsQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
