# Nhat ky phat trien

## Tuan 01 — Khoi tao REST API (mau de hoc)
- Du kien hoc: C# ASP.NET Core Minimal API, GET/POST, JSON, Postman.
- Ban dau: student va course luu RAM, du lieu khoi tao san.
- Viec can nguoi nhan tu xac nhan: [ ] Chay API [ ] Test Postman [ ] Ghi commit GitHub.

## Tuan 02 — REST API va Postman
- Da xay dung REST API bang ASP.NET Core Minimal API cho sinh vien va hoc phan.
- Da them GET danh sach/chi tiet va POST tao sinh vien, hoc phan; du lieu luu tam trong RAM.
- Da bo sung kiem tra du lieu rong, ma trung va so tin chi khong hop le; tra cac ma HTTP phu hop.
- Da tao Postman collection de import va gui cac request GET/POST.

## Tuan 03 — GraphQL va gRPC
- Da them GraphQL endpoint `/graphql` bang Hot Chocolate.
- Da tach Student Service va Course Service voi contract gRPC `.proto`.
- Da them schema `Student`, `Course`, `Enrollment`.
- Da bo sung query danh sach/chi tiet va truy van long Enrollment-Course.
- Da bo sung loc theo hoc ky, hoc phan va trang thai.
- Da bo sung mutation cap nhat trang thai dang ky.
- Da bo sung mapping loi tu gRPC sang ma loi GraphQL.

## Tuan 04 — Chuong 5: EduSubmit tach nhan bai va cham bai
- Da tach Submission.GrpcApi va Grading.GrpcService thanh hai tien trinh.
- Da them hop dong gRPC grading.proto cho dich vu cham bai.
- Da them REST endpoint POST /api/submissions va luong REST -> gRPC -> REST trong Submission.GrpcApi.
- Da xu ly RpcException: INVALID_ARGUMENT, DEADLINE_EXCEEDED, UNAVAILABLE, CANCELLED va INTERNAL.
- Da them deadline va cancellation cho loi goi gRPC tu Submission.GrpcApi.
- Da chay thu hai service rieng tren cong 5100 va 5101; khi Grading service dung, REST API tra 503.

## Tuan 05 — Chuong 6: EduSubmit voi RabbitMQ
- Da them cac project Submission.Api, Grading.Worker va EduSubmit.Contracts o thu muc goc, giu lai luong gRPC cu trong Submission.GrpcApi.
- Da them `EduSubmit.Contracts` voi `GradingJobMessage` va `MessagingNames.GradingQueue`.
- Submission.Api publish grading job vao queue `edusubmit.grading.jobs` va tra `202 Accepted`, `Processing` cung URL kiem tra trang thai.
- Grading.Worker nhan message va ACK sau khi xu ly cham bai thanh cong.
- Da bo sung lenh chay RabbitMQ bang Docker va huong dan thu nghiem worker dung/chay nhieu worker.

## Tuan 06 — Chuong 7: Pub/sub va thong bao real-time
- Da mo rong `EduSubmit.Contracts` voi `SubmissionReceivedEvent` va `SubmissionGradedEvent`.
- Da them topic exchange `edusubmit.submission.events` voi cac routing key `submission.received` va `submission.graded`.
- `Submission.Api` phat job vao queue va phat su kien `SubmissionReceived` len topic exchange.
- `Grading.Worker` chuan bi su kien `SubmissionGraded`, publish thanh cong truoc khi ACK job.
- Da them `Notification.Api` voi queue rieng `edusubmit.notification.submission-graded`, kho thong bao trong bo nho va SignalR hub `/hubs/submissions`.
- Da them console `Submission.RealtimeClient` gui bai nho va theo doi thong bao qua nhom SignalR.
- Da them `Analytics.Api` voi queue rieng `edusubmit.analytics.submission-events`, bind ca hai routing key va ghi log hai loai su kien.
