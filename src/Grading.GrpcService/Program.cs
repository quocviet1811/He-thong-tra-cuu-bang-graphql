using Grpc.Core;
using GrpcSubmission.Grading;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5101, listenOptions =>
        listenOptions.Protocols =
            Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
});

builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<GradingGrpcService>();
app.MapGet("/", () => Results.Ok(new
{
    service = "Grading.GrpcService",
    protocol = "gRPC",
    port = 5101
}));
app.Run();

public sealed class GradingGrpcService : GradingService.GradingServiceBase
{
    public override Task<GradeSubmissionReply> GradeSubmission(
        GradeSubmissionRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.SubmissionId))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "SubmissionId khong duoc de trong."));
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Content khong duoc de trong."));
        }

        return Task.FromResult(new GradeSubmissionReply
        {
            SubmissionId = request.SubmissionId,
            Score = 100,
            Feedback = "Da nhan va cham bai."
        });
    }
}
