using Grpc.Core;
using Grpc.Net.Client;
using HotChocolate;
using LearningLookup.Contracts.Course;
using LearningLookup.Contracts.Student;

var builder = WebApplication.CreateBuilder(args);

var studentChannel = GrpcChannel.ForAddress("http://localhost:5001");
var courseChannel = GrpcChannel.ForAddress("http://localhost:5002");
builder.Services.AddSingleton(studentChannel);
builder.Services.AddSingleton(courseChannel);
builder.Services.AddSingleton(
    _ => new StudentService.StudentServiceClient(studentChannel));
builder.Services.AddSingleton(
    _ => new CourseService.CourseServiceClient(courseChannel));

builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddMutationType<Mutation>()
    .AddType<Student>()
    .AddType<Course>()
    .AddType<Enrollment>()
    .AddTypeExtension<StudentExtensions>()
    .AddTypeExtension<EnrollmentExtensions>();

var app = builder.Build();
app.MapGraphQL("/graphql");
app.MapGet("/", () => Results.Ok(new
{
    service = "LearningLookup.GraphQLApi",
    graphqlEndpoint = "/graphql"
}));
app.Run();

public sealed record Student(int Id, string StudentCode, string FullName);
public sealed record Course(int Id, string CourseCode, string Title, string Semester);
public sealed record Enrollment(int Id, int StudentId, int CourseId, string Status);

public sealed class Query
{
    public async Task<IReadOnlyList<Student>> GetStudents(
        [Service] StudentService.StudentServiceClient studentClient)
    {
        var response = await studentClient.GetStudentsAsync(new GetStudentsRequest());
        return response.Students
            .Select(item => new Student(item.Id, item.StudentCode, item.FullName))
            .ToList();
    }

    public async Task<Student?> GetStudent(
        int id,
        [Service] StudentService.StudentServiceClient studentClient)
    {
        try
        {
            var response = await studentClient.GetStudentAsync(new GetStudentRequest { Id = id });
            var item = response.Student;
            return item is null
                ? null
                : new Student(item.Id, item.StudentCode, item.FullName);
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<Course>> GetCourses(
        string? semester,
        [Service] CourseService.CourseServiceClient courseClient)
    {
        var response = await courseClient.GetCoursesAsync(new GetCoursesRequest
        {
            Semester = semester ?? string.Empty
        });
        return response.Courses
            .Select(item => new Course(item.Id, item.CourseCode, item.Title, item.Semester))
            .ToList();
    }

    public async Task<Course?> GetCourse(
        int id,
        [Service] CourseService.CourseServiceClient courseClient)
    {
        try
        {
            var response = await courseClient.GetCourseAsync(new GetCourseRequest { Id = id });
            var item = response.Course;
            return item is null
                ? null
                : new Course(item.Id, item.CourseCode, item.Title, item.Semester);
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
    }
}

[ExtendObjectType(typeof(Student))]
public sealed class StudentExtensions
{
    public async Task<IReadOnlyList<Enrollment>> GetEnrollments(
        [Parent] Student student,
        string? semester,
        string? courseId,
        string? status,
        [Service] CourseService.CourseServiceClient courseClient)
    {
        var response = await courseClient.GetEnrollmentsAsync(new GetEnrollmentsRequest
        {
            StudentId = student.Id,
            Semester = semester ?? string.Empty,
            CourseId = courseId ?? string.Empty,
            Status = status ?? string.Empty
        });
        return response.Enrollments
            .Select(item => new Enrollment(item.Id, item.StudentId, item.CourseId, item.Status))
            .ToList();
    }
}

[ExtendObjectType(typeof(Enrollment))]
public sealed class EnrollmentExtensions
{
    public async Task<Course?> GetCourse(
        [Parent] Enrollment enrollment,
        [Service] CourseService.CourseServiceClient courseClient)
    {
        try
        {
            var response = await courseClient.GetCourseAsync(
                new GetCourseRequest { Id = enrollment.CourseId });
            var item = response.Course;
            return item is null
                ? null
                : new Course(item.Id, item.CourseCode, item.Title, item.Semester);
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
    }
}

public sealed class Mutation
{
    public async Task<Enrollment> UpdateEnrollmentStatus(
        int enrollmentId,
        string status,
        [Service] CourseService.CourseServiceClient courseClient)
    {
        try
        {
            var response = await courseClient.UpdateEnrollmentStatusAsync(
                new UpdateEnrollmentStatusRequest
                {
                    EnrollmentId = enrollmentId,
                    Status = status
                });
            var item = response.Enrollment;
            if (item is null)
            {
                throw new GraphQLException(
                    ErrorBuilder.New()
                        .SetMessage("Khong nhan duoc du lieu dang ky tu Course Service.")
                        .SetCode("INTERNAL")
                        .Build());
            }

            return new Enrollment(item.Id, item.StudentId, item.CourseId, item.Status);
        }
        catch (RpcException exception)
        {
            var code = exception.StatusCode switch
            {
                StatusCode.NotFound => "NOT_FOUND",
                StatusCode.InvalidArgument => "INVALID_ARGUMENT",
                StatusCode.Unavailable => "UNAVAILABLE",
                StatusCode.DeadlineExceeded => "DEADLINE_EXCEEDED",
                _ => "INTERNAL"
            };

            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(exception.Status.Detail)
                    .SetCode(code)
                    .Build());
        }
    }
}
