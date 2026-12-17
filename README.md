# Đề tài 19 - Hệ thống tra cứu dữ liệu học tập bằng GraphQL

Project minh họa kiến trúc nhiều service: GraphQL API tổng hợp dữ liệu từ Student Service và Course Service qua gRPC.

## Kiến trúc

- `LearningLookup.Api`: REST API mẫu về sinh viên và học phần (tuần 1–2)
- `LearningLookup.GraphQLApi`: GraphQL endpoint `POST /graphql` (tuần 3)
- `LearningLookup.StudentService`: gRPC service quản lý sinh viên (tuần 3)
- `LearningLookup.CourseService`: gRPC service quản lý học phần và đăng ký (tuần 3)
- `LearningLookup.Contracts`: contract `.proto` dùng chung (tuần 3)
- `Submission.Api`: REST API nhận bài nộp từ máy khách (tuần 4)
- `Grading.GrpcService`: gRPC service nội bộ chấm bài (tuần 4)
- `GrpcSubmissionSystem.slnx`: solution chạy riêng hai service EduSubmit
- REST API hiện có: bộ mẫu tuần 1 và tuần 2

## Chạy hệ thống

Mở ba terminal tại thư mục gốc:

```powershell
dotnet run --project LearningLookup.StudentService
dotnet run --project LearningLookup.CourseService
dotnet run --project LearningLookup.GraphQLApi --urls http://localhost:5286
```

GraphQL endpoint: `http://localhost:5286/graphql`

## Truy vấn danh sách sinh viên

```graphql
query {
  students {
    id
    studentCode
    fullName
  }
}
```

## Truy vấn sinh viên và học phần lồng nhau

```graphql
query {
  student(id: 1) {
    id
    studentCode
    fullName
    enrollments(semester: "2026-1", status: "REGISTERED") {
      id
      status
      course {
        id
        courseCode
        title
        semester
      }
    }
  }
}
```

Các tham số lọc của `enrollments` gồm `semester`, `courseId` và `status`.

## Mutation cập nhật trạng thái đăng ký

```graphql
mutation {
  updateEnrollmentStatus(
    enrollmentId: 1
    status: "COMPLETED"
  ) {
    id
    status
  }
}
```

Các trạng thái hợp lệ: `REGISTERED`, `COMPLETED`, `CANCELLED`.

## Mã lỗi

Course và Student Service ánh xạ lỗi gRPC sang lỗi GraphQL:

- `NOT_FOUND`
- `INVALID_ARGUMENT`
- `UNAVAILABLE`
- `DEADLINE_EXCEEDED`
- `INTERNAL`

## Tuần 4 - Chương 5: EduSubmit tách nhận bài và chấm bài

EduSubmit có hai tiến trình:

- `Submission.Api`: nhận REST từ máy khách bên ngoài.
- `Grading.GrpcService`: dịch vụ nội bộ chịu trách nhiệm chấm điểm.

Hai service dùng hợp đồng `grading.proto` để sinh các kiểu request/reply và mã gRPC. Luồng dữ liệu: máy khách gửi JSON tới `POST /api/submissions`, `Submission.Api` tạo `GradeSubmissionRequest`, gọi `Grading.GrpcService` qua gRPC và chuyển reply protobuf thành JSON.

Chạy hai tiến trình trong hai cửa sổ:

```powershell
dotnet run --project Grading.GrpcService --urls http://localhost:5101
dotnet run --project Submission.Api --urls http://localhost:5100
```

REST endpoint: `http://localhost:5100/api/submissions`

Submission API có deadline cho lời gọi gRPC và ánh xạ lỗi dịch vụ thành mã HTTP, gồm `503` khi dịch vụ nội bộ không khả dụng và `504` khi hết thời gian chờ.
