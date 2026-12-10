# Mô phỏng 3D máy tự động

App một file HTML (three.js) để mô phỏng máy: nạp STEP / STL, tạo trục thẳng / trục xoay, khớp robot 6 trục, khai báo bước chạy theo luồng, quét va chạm, tính tact time, xuất video.

| File | Dùng để |
|---|---|
| `index.html` | Bản chính, cần mạng (tải thư viện từ cdn.jsdelivr.net) |
| `index-offline.html` | Bản chạy không cần mạng, một file ~12 MB |
| `build-offline.ps1` | Làm lại `index-offline.html` sau mỗi lần sửa `index.html` |
| `offline-lib/` | Thư viện đã tải sẵn cho bản offline |
| `HUONG-DAN-MAY-MOI.md` | Hướng dẫn dựng mô phỏng một máy mới |
| `stl-ascii-sang-nhi-phan.ps1` | Đổi STL dạng chữ sang nhị phân |

Chạy: bấm đúp file html, mở bằng Chrome hoặc Edge. Lưu / mở dự án bằng file `.json` (không đưa file dự án lên repo).

Làm lại bản offline:

```powershell
powershell -ExecutionPolicy Bypass -File build-offline.ps1
```
