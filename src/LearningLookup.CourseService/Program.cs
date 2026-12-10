using Grpc.Core;
using LearningLookup.Contracts.Course;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5002, listenOptions =>
        listenOptions.Protocols =
            Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
});

builder.Services.AddGrpc();
var app = builder.Build();
app.MapGrpcService<CourseGrpcService>();
app.MapGet("/", () => Results.Ok(new
{
    service = "Course Service",
    protocol = "gRPC",
    port = 5002
}));
app.Run();

public sealed class CourseGrpcService : CourseService.CourseServiceBase
{
    private static readonly List<CourseDto> Courses =
    [
        new CourseDto { Id = 1, CourseCode = "CS101", Title = "Nhap mon lap trinh", Semester = "2026-1" },
        new CourseDto { Id = 2, CourseCode = "CS102", Title = "Co so du lieu", Semester = "2026-1" },
        new CourseDto { Id = 3, CourseCode = "CS103", Title = "Mang may tinh", Semester = "2026-2" }
    ];

    private static readonly List<EnrollmentDto> Enrollments =
    [
        new EnrollmentDto { Id = 1, StudentId = 1, CourseId = 1, Status = "REGISTERED" },
        new EnrollmentDto { Id = 2, StudentId = 1, CourseId = 2, Status = "COMPLETED" },
        new EnrollmentDto { Id = 3, StudentId = 2, CourseId = 1, Status = "REGISTERED" }
    ];

    public override Task<GetCoursesResponse> GetCourses(
        GetCoursesRequest request,
        ServerCallContext context)
    {
        var courses = Courses.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(request.Semester))
        {
            courses = courses.Where(item =>
                item.Semester.Equals(request.Semester, StringComparison.OrdinalIgnoreCase));
        }

        var response = new GetCoursesResponse();
        response.Courses.AddRange(courses);
        return Task.FromResult(response);
    }

    public override Task<GetCourseResponse> GetCourse(
        GetCourseRequest request,
        ServerCallContext context)
    {
        var course = Courses.FirstOrDefault(item => item.Id == request.Id);
        if (course is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, "Khong tim thay hoc phan."));
        }

        return Task.FromResult(new GetCourseResponse { Course = course });
    }

    public override Task<GetEnrollmentsResponse> GetEnrollments(
        GetEnrollmentsRequest request,
        ServerCallContext context)
    {
        var enrollments = Enrollments.AsEnumerable();
        if (request.StudentId > 0)
        {
            enrollments = enrollments.Where(item => item.StudentId == request.StudentId);
        }
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            enrollments = enrollments.Where(item =>
                item.Status.Equals(request.Status, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(request.CourseId))
        {
            enrollments = enrollments.Where(item =>
                item.CourseId.ToString().Equals(request.CourseId, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(request.Semester))
        {
            enrollments = enrollments.Where(item =>
                Courses.FirstOrDefault(course => course.Id == item.CourseId)?.Semester
                    .Equals(request.Semester, StringComparison.OrdinalIgnoreCase) == true);
        }

        var response = new GetEnrollmentsResponse();
        response.Enrollments.AddRange(enrollments);
        return Task.FromResult(response);
    }

    public override Task<UpdateEnrollmentStatusResponse> UpdateEnrollmentStatus(
        UpdateEnrollmentStatusRequest request,
        ServerCallContext context)
    {
        var allowedStatuses = new[] { "REGISTERED", "COMPLETED", "CANCELLED" };
        var status = request.Status.Trim().ToUpperInvariant();
        if (!allowedStatuses.Contains(status))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Trang thai dang ky khong hop le."));
        }

        var enrollment = Enrollments.FirstOrDefault(item => item.Id == request.EnrollmentId);
        if (enrollment is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound,
                "Khong tim thay luot dang ky."));
        }

        enrollment.Status = status;
        return Task.FromResult(new UpdateEnrollmentStatusResponse { Enrollment = enrollment });
    }
}
