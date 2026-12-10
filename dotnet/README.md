# ASoft.Sim3D — hiện mô phỏng 3D trong app chính và gọi bước qua API (PoC)

Phương án A trong `workspace/engineering-rnd/2026-12-10-phan-tich-xuat-mo-phong-thanh-dll.md`.

## Thành phần

| Thư mục | Là gì |
|---|---|
| `ASoft.Sim3D/` | DLL (.NET Framework 4.8, C# 7.3): `Sim3DView` là UserControl WPF bọc WebView2, chạy `index-offline.html` ở chế độ viewer. Build xong có `sim3d\viewer.html` cạnh DLL. |
| `Sim3DDemo/` | App WPF thử, thay cho app chính: nút mở gói, chọn luồng / bước, chạy bước, chạy luồng, chế độ gương, nhật ký sự kiện. |

## Quy trình

1. Dựng máy trong app mô phỏng, đặt **tên bước** rõ ràng (app chính gọi bước theo tên).
2. Bấm **Xuất gói app chính** → `<tên máy>.sim3d` (Downloads).
3. App chính: đặt `Sim3DView` lên cửa sổ, rồi:

```csharp
await sim.InitAsync();
await sim.LoadAsync(@"D:\Recipe\HEE2610-01.sim3d");
sim.StepCompleted += (s, e) => Log(e.Lane + " / " + e.Step + " xong");
await sim.RunStepAsync("Robot", "Pick tray");      // chờ bước chạy xong mới trả về
await sim.RunStepAsync("Robot", "#3");             // hoặc theo thứ tự bước trong luồng
await sim.SetAxesAsync(new Dictionary<string, double> { { "J1", 45 }, { "Trục 8", 312.5 } });   // gương theo máy thật
```

## API

| Hàm | Lệnh JSON | Ghi chú |
|---|---|---|
| `LoadAsync(path)` | `load` | Trả danh sách luồng, bước, trục, tổng thời gian |
| `ListAsync()` | `list` | |
| `RunStepAsync(lane, step)` | `runStep` | Tên bước không phân biệt hoa thường, hoặc `#n`. Bước lặp nhiều vòng: lấy lần chạy kế tiếp sau thời điểm hiện tại |
| `RunLaneAsync(lane)` / `RunAllAsync()` | `runLane` / `runAll` | |
| `StopAsync()` / `HomeAsync()` | `stop` / `home` | Lệnh mới cắt lệnh đang chạy (sự kiện `StepStopped`) |
| `SetTimeAsync(t)` | `setTime` | Nhảy tới thời điểm t (s) |
| `SetAxesAsync(dict)` | `setAxes` | Chế độ gương: tên trục → mm / độ |
| `CameraAsync(n)` / `SetSpeedAsync(x)` | `camera` / `setSpeed` | Góc máy quay đã ghi; tốc độ x thời gian thực |
| sự kiện | `stepStarted`, `stepCompleted`, `stepStopped` | |

Giao thức JSON `{ id, cmd, args }` → `{ id, ok, result | error }` dùng chung, sau này bọc TCP được.

## Giới hạn của PoC

- Chế độ kịch bản chạy lại **đúng đoạn thời gian của bước trên dòng thời gian mô phỏng**: các luồng khác chạy cùng lúc như trong mô phỏng. App chính gọi bước lệch thứ tự so với mô phỏng thì máy nhảy về trạng thái lúc bắt đầu bước đó. Muốn mỗi cụm chạy độc lập theo app chính → dùng chế độ gương, hoặc làm tiếp phần "thời gian riêng từng luồng".
- Chế độ gương chỉ đặt vị trí trục; chưa có lệnh gắp / nhả vật.
- Viewer tắt kiểm va chạm cho nhẹ.
- Cần WebView2 Runtime (Windows 11 có sẵn).

## Build và tự kiểm

```powershell
powershell -ExecutionPolicy Bypass -File ..\build-offline.ps1
dotnet build Sim3DDemo -c Release
Sim3DDemo\bin\Release\net48\Sim3DDemo.exe "<gói>.sim3d" --selftest
```

`--selftest` tự chạy lần lượt các bước của luồng đầu, thử chế độ gương và tên sai, ghi `selftest.log` và ảnh `selftest-*.png` cạnh exe rồi thoát.
