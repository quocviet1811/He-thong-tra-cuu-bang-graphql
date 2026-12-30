using EduSubmit.Contracts;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<GradingWorker>();
await builder.Build().RunAsync();

public sealed class GradingWorker(
    ILogger<GradingWorker> logger,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var rabbitMqPort = configuration.GetValue<int?>("RabbitMQ:Port") ?? 5672;
        var connectionFactory = new ConnectionFactory
        {
            HostName = "localhost",
            Port = rabbitMqPort
        };
        await using var connection =
            await connectionFactory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            logger.LogInformation(
                "Received grading job delivery {DeliveryTag}",
                eventArgs.DeliveryTag);

            try
            {
                var message = System.Text.Json.JsonSerializer
                    .Deserialize<GradingJobMessage>(eventArgs.Body.Span)
                    ?? throw new InvalidOperationException("Grading job message is empty.");

                var score = Grade(message.AnswerText);
                await PublishGradedEventAsync(
                    channel,
                    message,
                    score,
                    stoppingToken);
                await channel.BasicAckAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to process grading job delivery {DeliveryTag}",
                    eventArgs.DeliveryTag);
                throw;
            }
        };

        await channel.BasicConsumeAsync(
            queue: MessagingNames.GradingQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private static int Grade(string answerText)
    {
        var normalized = answerText.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? 0 : 8;
    }

    private async Task PublishGradedEventAsync(
        IChannel channel,
        GradingJobMessage message,
        int score,
        CancellationToken cancellationToken)
    {
        var gradedEvent = new SubmissionGradedEvent(
            message.SubmissionId,
            message.StudentId,
            score,
            "Graded",
            DateTimeOffset.UtcNow);

        var body = System.Text.Json.JsonSerializer
            .SerializeToUtf8Bytes(gradedEvent);
        var properties = new BasicProperties
        {
            Persistent = true,
            Type = nameof(SubmissionGradedEvent)
        };

        await channel.BasicPublishAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionGradedRoutingKey,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Published SubmissionGraded event for submission {SubmissionId}",
            message.SubmissionId);
    }
}
