using Grpc.Core;
using LearningLookup.Contracts.Student;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5001, listenOptions =>
        listenOptions.Protocols =
            Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
});

builder.Services.AddGrpc();
var app = builder.Build();
app.MapGrpcService<StudentGrpcService>();
app.MapGet("/", () => Results.Ok(new
{
    service = "Student Service",
    protocol = "gRPC",
    port = 5001
}));
app.Run();

public sealed class StudentGrpcService : StudentService.StudentServiceBase
{
    private static readonly List<StudentDto> Students =
    [
        new StudentDto { Id = 1, StudentCode = "SV001", FullName = "Nguyen Van An" },
        new StudentDto { Id = 2, StudentCode = "SV002", FullName = "Tran Thi Binh" },
        new StudentDto { Id = 3, StudentCode = "SV003", FullName = "Le Minh Chau" }
    ];

    public override Task<GetStudentsResponse> GetStudents(
        GetStudentsRequest request,
        ServerCallContext context)
    {
        var response = new GetStudentsResponse();
        response.Students.AddRange(Students);
        return Task.FromResult(response);
    }

    public override Task<GetStudentResponse> GetStudent(
        GetStudentRequest request,
        ServerCallContext context)
    {
        var student = Students.FirstOrDefault(item => item.Id == request.Id);
        if (student is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, "Khong tim thay sinh vien."));
        }

        return Task.FromResult(new GetStudentResponse { Student = student });
    }
}
