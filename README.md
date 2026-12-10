# Đề tài 19 - Hệ thống tra cứu dữ liệu học tập bằng GraphQL

Project minh họa kiến trúc nhiều service: GraphQL API tổng hợp dữ liệu từ Student Service và Course Service qua gRPC.

## Kiến trúc

- `src/LearningLookup.GraphQLApi`: GraphQL endpoint `POST /graphql`
- `src/LearningLookup.StudentService`: gRPC service quản lý sinh viên
- `src/LearningLookup.CourseService`: gRPC service quản lý học phần và đăng ký
- `src/LearningLookup.Contracts`: contract `.proto` dùng chung
- REST API hiện có: bộ mẫu tuần 1 và tuần 2

## Chạy hệ thống

Mở ba terminal tại thư mục gốc:

```powershell
dotnet run --project src/LearningLookup.StudentService
dotnet run --project src/LearningLookup.CourseService
dotnet run --project src/LearningLookup.GraphQLApi --urls http://localhost:5286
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
