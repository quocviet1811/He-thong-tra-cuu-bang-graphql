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
- Da tach Submission.Api va Grading.GrpcService thanh hai tien trinh.
- Da them hop dong gRPC grading.proto cho dich vu cham bai.
- Da them REST endpoint POST /api/submissions va luong REST -> gRPC -> REST.
- Da xu ly RpcException: INVALID_ARGUMENT, DEADLINE_EXCEEDED, UNAVAILABLE, CANCELLED va INTERNAL.
- Da them deadline va cancellation cho loi goi gRPC tu Submission.Api.
- Da chay thu hai service rieng tren cong 5100 va 5101; khi Grading service dung, REST API tra 503.
