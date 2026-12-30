# Đề tài 19 - Hệ thống tra cứu dữ liệu học tập bằng GraphQL

Project minh họa kiến trúc nhiều service: GraphQL API tổng hợp dữ liệu từ Student Service và Course Service qua gRPC.

## Kiến trúc

- `LearningLookup.Api`: REST API mẫu về sinh viên và học phần (tuần 1–2)
- `LearningLookup.GraphQLApi`: GraphQL endpoint `POST /graphql` (tuần 3)
- `LearningLookup.StudentService`: gRPC service quản lý sinh viên (tuần 3)
- `LearningLookup.CourseService`: gRPC service quản lý học phần và đăng ký (tuần 3)
- `LearningLookup.Contracts`: contract `.proto` dùng chung (tuần 3)
- `Submission.GrpcApi`: REST API mẫu nhận bài và gọi gRPC chấm bài (tuần 4)
- `Grading.GrpcService`: gRPC service nội bộ chấm bài (tuần 4)
- `GrpcSubmissionSystem.slnx`: solution chạy riêng hai service EduSubmit
- `Submission.Api`, `Grading.Worker`, `EduSubmit.Contracts`: luồng RabbitMQ bất đồng bộ (chương 6)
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

## Tuần 4 - Chương 5: EduSubmit tách nhận bài và chấm bài qua gRPC

EduSubmit có hai tiến trình:

- `Submission.GrpcApi`: nhận REST từ máy khách bên ngoài.
- `Grading.GrpcService`: dịch vụ nội bộ chịu trách nhiệm chấm điểm.

Hai service dùng hợp đồng `grading.proto` để sinh các kiểu request/reply và mã gRPC. Luồng dữ liệu: máy khách gửi JSON tới `POST /api/submissions`, `Submission.GrpcApi` tạo `GradeSubmissionRequest`, gọi `Grading.GrpcService` qua gRPC và chuyển reply protobuf thành JSON.

Chạy hai tiến trình trong hai cửa sổ:

```powershell
dotnet run --project Grading.GrpcService --urls http://localhost:5101
dotnet run --project Submission.GrpcApi --urls http://localhost:5100
```

REST endpoint: `http://localhost:5100/api/submissions`

Submission API có deadline cho lời gọi gRPC và ánh xạ lỗi dịch vụ thành mã HTTP, gồm `503` khi dịch vụ nội bộ không khả dụng và `504` khi hết thời gian chờ.

## Chương 6 - EduSubmit với RabbitMQ

Các project `Submission.Api`, `Grading.Worker` và `EduSubmit.Contracts` ở thư mục gốc tách luồng HTTP khỏi luồng chấm bài:

```text
Submission.Api
    ↓ GradingJobMessage
RabbitMQ: edusubmit.grading.jobs
    ↓
Grading.Worker
```

`EduSubmit.Contracts` dùng chung giữa API và worker. `GradingJobMessage` mang các trường `SubmissionId`, `AssignmentId`, `StudentId`, `AnswerText` và `SubmittedAt`; tên queue được khai báo tại `MessagingNames.GradingQueue`.

Khi nhận `POST /api/submissions`, API tạo `SubmissionId`, gửi công việc vào RabbitMQ và trả `202 Accepted` với `status=Processing` cùng `statusUrl`. Dùng `GET` tại URL đó để xem trạng thái hiện tại. Phần B6 chỉ nêu trạng thái ban đầu `Processing`; worker ACK message sau khi xử lý chấm bài thành công.

### Chạy

Khởi động RabbitMQ:

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Chạy API và worker ở các terminal riêng:

```powershell
dotnet run --project Submission.Api --urls http://localhost:5200
dotnet run --project Grading.Worker
```

### Thử nghiệm queue

- Giữ RabbitMQ và API chạy, dừng worker; gửi bài nộp và API vẫn trả `Processing`.
- Khởi động lại worker để nhận các message đang chờ.
- Chạy 2–3 worker và gửi nhiều bài nộp để quan sát RabbitMQ phân phối message giữa các worker.

REST, gRPC và queue đáp ứng các nhu cầu khác nhau:

| Tiêu chí | REST | gRPC | Queue |
| --- | --- | --- | --- |
| Kiểu giao tiếp | Đồng bộ | Đồng bộ/streaming | Bất đồng bộ |
| Kết quả | Thường trả ngay | Thường trả ngay | Có thể trả sau |
| Coupling thời gian | Cao | Cao | Thấp |
| Tải đột biến | Xử lý trực tiếp | Xử lý trực tiếp | Có buffer |
| Phù hợp | API ngoài | API nội bộ nhanh | Công việc nền |

## Chương 7 - Pub/sub và thông báo real-time

Luồng hướng sự kiện của EduSubmit sử dụng topic exchange `edusubmit.submission.events`:

```text
Submission.Api
  -> queue edusubmit.grading.jobs
  -> exchange edusubmit.submission.events: submission.received

Grading.Worker
  -> exchange edusubmit.submission.events: submission.graded

submission.graded
  -> edusubmit.notification.submission-graded -> Notification.Api -> SignalR
  -> edusubmit.analytics.submission-events -> Analytics.Api
```

Các project mới:

- `Notification.Api`: nhận `SubmissionGraded`, lưu thông báo trong bộ nhớ, đẩy kết quả qua SignalR và ghi `submission-notifications.json`.
- `Submission.RealtimeClient`: gửi bài nộp, tham gia nhóm SignalR theo `submissionId` và chờ callback `SubmissionGraded`.
- `Analytics.Api`: tạo queue riêng và nhận cả `SubmissionReceived` lẫn `SubmissionGraded`.
- `EduSubmit.Contracts`: chứa job và các event dùng chung.

### Chạy hệ thống Chapter 7

Khởi động RabbitMQ:

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Mở các terminal riêng:

```powershell
dotnet run --project Submission.Api --urls http://localhost:5200
dotnet run --project Grading.Worker
dotnet run --project Notification.Api --urls http://localhost:5300
dotnet run --project Analytics.Api
dotnet run --project Submission.RealtimeClient -- http://localhost:5200 http://localhost:5300
```

Console client kết nối `/hubs/submissions`, gửi bài nộp tới `POST /api/submissions`, tham gia nhóm theo `submissionId`, rồi nhận callback `SubmissionGraded`.
