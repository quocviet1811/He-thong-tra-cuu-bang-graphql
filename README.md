# De tai 19 - He thong tra cuu du lieu hoc tap (ban khoi dau v0.1)

## Muc dich
Day la **project mau REST API de thuc hanh 2 bai dau** cua mon Phat trien Ung dung, chua phai he thong GraphQL hoan chinh.
Code ASP.NET Core Minimal API duoc **tai su dung va dieu chinh tu project Bai2.2/Catalog.Api** de lam viec voi Sinh vien va Hoc phan.

## Da lam duoc
- Tao project .NET 8 Web API bang C#.
- Luu danh sach sinh vien va hoc phan tam thoi trong RAM (`List<T>`).
- Lay danh sach, lay chi tiet theo ID (HTTP GET).
- Them sinh vien va hoc phan (HTTP POST).
- Kiem tra thong tin rong, ma bi trung, so tin chi khong hop le.
- Tra ma HTTP `200 OK`, `201 Created`, `400 Bad Request`, `404 Not Found`.
- Kiem thu bang Postman (da co file Collection de import).

## Chua lam (bat buoc o de tai cuoi ky)
- **GraphQL**: endpoint `POST /graphql`, schema Student/Course/Enrollment, query long nhau, filter, pagination, mutation.
- **gRPC**: ket noi GraphQL API toi Student Service va Course Service rieng.
- **Database**: Student DB va Course DB rieng biet (hien tai tat API la mat du lieu POST).
- Loc, phan trang theo schema GraphQL; xu ly loi khi service phia sau bi ngat.

**Luu y:** Cac endpoint REST trong mau la buoc tap lam quen, khong thay the cho GraphQL/gRPC theo yeu cau de tai 19.

## Yeu cau may
- .NET SDK 8 (kiem tra `dotnet --version`).
- VS Code / Visual Studio va Postman.
- Khong can database hay RabbitMQ, khong can cai NuGet packages them.

## Chay project (PowerShell tai thu muc goc)

```powershell
dotnet run --project src/LearningLookup.Api --launch-profile http
```

Mac dinh: `http://localhost:5286` (kiem tra dong `Now listening on:` trong Terminal).

## API da co

| Method | Path | Ket qua |
|---|---|---|
| GET | `/` | Kiem tra API dang chay |
| GET | `/students` | Danh sach sinh vien |
| GET | `/students/1` | Chi tiet sinh vien ID 1 |
| POST | `/students` | Tao sinh vien moi |
| GET | `/courses` | Danh sach hoc phan |
| GET | `/courses/1` | Chi tiet hoc phan ID 1 |
| POST | `/courses` | Tao hoc phan moi |

POST `http://localhost:5286/students`, Body -> raw -> JSON:

```json
{
  "studentCode": "SV004",
  "fullName": "Pham Van D"
}
```

POST `http://localhost:5286/courses`, Body -> raw -> JSON:

```json
{
  "courseCode": "CS104",
  "title": "Cong nghe phan mem",
  "credits": 3
}
```

Thu `GET /students/999` de thay `404`, hoac POST ma sinh vien trung (`SV001`) de thay `400`.

## Import Postman
1. Mo Postman, chon **Import**.
2. Chon file `postman/LearningLookup-v0.1.postman_collection.json`.
3. Run API truoc; collection co bien `baseUrl = http://localhost:5286`.
4. Gui cac request GET/POST, kiem tra status va JSON.

## Trinh tu phat trien de tai (du kien)
1. v0.1: REST API quan ly sinh vien/hoc phan bang du lieu RAM (da co trong mau).
2. Sau khi hoc cau truc du lieu/phuc vu truy van: mo rong Enrollment (sinh vien dang ky hoc phan).
3. Sau khi hoc GraphQL: tao schema Query/Mutation theo de bai va POST `/graphql`.
4. Sau khi hoc gRPC: tach Student Service / Course Service, ket noi tu GraphQL API.
5. Sau khi hoc DB: luu du lieu ben vung, bo sung test va README.

> Neu gui cho ban khac: nguoi nhan nen tu chay, hieu, tu sua va ghi commit dung phan da thuc su thuc hien.
