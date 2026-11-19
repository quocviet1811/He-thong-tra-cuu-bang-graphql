// De tai 19 - He thong tra cuu du lieu hoc tap
// Ban hoc tap v0.1: su dung ASP.NET Core Minimal API va Postman.
// CHUA su dung GraphQL, gRPC hoac database.

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Du lieu mau trong RAM: dung server la mat nhung thay doi da POST.
var students = new List<StudentDto>
{
    new(1, "SV001", "Nguyen Van An"),
    new(2, "SV002", "Tran Thi Binh"),
    new(3, "SV003", "Le Minh Chau")
};

var courses = new List<CourseDto>
{
    new(1, "CS101", "Nhap mon lap trinh", 3),
    new(2, "CS102", "Co so du lieu", 3),
    new(3, "CS103", "Mang may tinh", 2)
};

// API goc de xem server co dang chay khong.
app.MapGet("/", () => Results.Ok(new
{
    service = "LearningLookup.Api",
    version = "0.1",
    status = "running",
    note = "REST practice only - GraphQL/gRPC not implemented"
}));

// ===== STUDENT - tai su dung MAPGET/MAPPOST tu Catalog.Api =====
app.MapGet("/students", () => Results.Ok(students));

app.MapGet("/students/{id:int}", (int id) =>
{
    var student = students.FirstOrDefault(s => s.Id == id);
    return student is null
        ? Results.NotFound(new ApiError("STUDENT_NOT_FOUND", "Khong tim thay sinh vien."))
        : Results.Ok(student);
});

app.MapPost("/students", (CreateStudentRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.StudentCode) ||
        string.IsNullOrWhiteSpace(request.FullName))
    {
        return Results.BadRequest(new ApiError(
            "INVALID_STUDENT", "Ma sinh vien va ho ten khong duoc de trong."));
    }

    var code = request.StudentCode.Trim();
    if (students.Any(s => string.Equals(s.StudentCode, code, StringComparison.OrdinalIgnoreCase)))
    {
        return Results.BadRequest(new ApiError("DUPLICATE_STUDENT", "Ma sinh vien da ton tai."));
    }

    var student = new StudentDto(
        students.Count == 0 ? 1 : students.Max(s => s.Id) + 1,
        code,
        request.FullName.Trim());

    students.Add(student);
    return Results.Created($"/students/{student.Id}", student);
});

// ===== COURSE =====
app.MapGet("/courses", () => Results.Ok(courses));

app.MapGet("/courses/{id:int}", (int id) =>
{
    var course = courses.FirstOrDefault(c => c.Id == id);
    return course is null
        ? Results.NotFound(new ApiError("COURSE_NOT_FOUND", "Khong tim thay hoc phan."))
        : Results.Ok(course);
});

app.MapPost("/courses", (CreateCourseRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.CourseCode) ||
        string.IsNullOrWhiteSpace(request.Title) ||
        request.Credits <= 0)
    {
        return Results.BadRequest(new ApiError(
            "INVALID_COURSE", "Ma, ten hoc phan phai co gia tri; so tin chi phai lon hon 0."));
    }

    var code = request.CourseCode.Trim();
    if (courses.Any(c => string.Equals(c.CourseCode, code, StringComparison.OrdinalIgnoreCase)))
    {
        return Results.BadRequest(new ApiError("DUPLICATE_COURSE", "Ma hoc phan da ton tai."));
    }

    var course = new CourseDto(
        courses.Count == 0 ? 1 : courses.Max(c => c.Id) + 1,
        code,
        request.Title.Trim(),
        request.Credits);

    courses.Add(course);
    return Results.Created($"/courses/{course.Id}", course);
});


app.Run();

// Model du lieu: lam quen voi record, DTO va JSON.
record StudentDto(int Id, string StudentCode, string FullName);
record CreateStudentRequest(string StudentCode, string FullName);
record CourseDto(int Id, string CourseCode, string Title, int Credits);
record CreateCourseRequest(string CourseCode, string Title, int Credits);
record ApiError(string Code, string Message);
