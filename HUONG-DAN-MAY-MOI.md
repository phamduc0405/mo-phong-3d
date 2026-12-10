# Hướng dẫn mô phỏng một máy mới (app mô phỏng STL / STEP)

App: `workspace/engineering-rnd/mo-phong-stl/index.html` (mở bằng trình duyệt, Ctrl + F5 khi có bản mới).
Thứ tự làm: **dựng máy → chia luồng → khai báo bước → lặp → kiểm tra**. Mỗi bước lưu dự án một lần ("Lưu dự án").

## 1. Dựng máy

| Việc | Cách làm |
|---|---|
| Nạp bản vẽ | Kéo file STEP (giữ cây lắp ráp và tên) vào giữa màn hình. |
| Gom chi tiết chuyển động | Mục **Cây lắp ráp STEP**: bấm tên cụm → ô tên → **Gom thành chi tiết**. Phần còn lại là khung đứng yên. |
| Tạo trục | **+ Trục thẳng** / **+ Trục xoay**: đặt tâm, hướng, giới hạn min / max, tốc độ, gia tốc. |
| Gắn chi tiết vào trục | Chọn chi tiết → Thuộc tính → **Gắn vào trục**. Trục con gắn vào trục cha (vd TrZ gắn vào TrX). |
| Robot | Làm theo skill `khop-robot-mo-phong`: 6 khớp J1..J6 lồng nhau, J6 → **Đặt TCP**, sau đó jog được theo X Y Z. |
| Hàng / tray | Chọn chi tiết chồng tray → Thuộc tính → **Tách cụm con** (2 cấp: từng tray + từng món hàng). Vật nằm trên vật khác **tự đi theo**, không cần khai báo gắp. |

| Gọn cây chi tiết | Ctrl / Shift + click chọn nhiều → chuột phải: **Gom nhóm trong cây** (mỗi cái vẫn gắp riêng được), **Gộp thành 1 chi tiết** (thành một khối, không gắp riêng nữa), **Gắn vào trục** (vd cả chồng tray lên trục băng tải), Ẩn, Xoá. |

Kiểm tra: jog từng trục, xem chi tiết đi đúng hướng; chọn chi tiết ở cây thấy khung vàng đúng chỗ.

## 2. Chia luồng (mỗi cụm chạy độc lập một luồng)

Vd: Conveyor, Lifting, Transfer, Robot, Kẹp film. Bấm **+ Luồng**, bấm đúp để đổi tên.
Mọi luồng bắt đầu cùng lúc ở t = 0. Mỗi trục chỉ nên do **một** luồng điều khiển.

## 3. Khai báo bước trong từng luồng

| Bước | Dùng khi |
|---|---|
| Trục → đích | Chạy một trục tới vị trí (jog rồi **+ Teach**, hoặc ＋ → "Trục"). Tích ∥ để chạy song song với bước trên. |
| 🤖 Robot → Pn | Jog robot tới điểm rồi **+ Teach** (một dòng cho cả 6 khớp, lưu X Y Z RX RY RZ). |
| ✊ Gắp / ✋ Nhả | Gắn vật vào trục (vd J6, TrZ) / đặt vật xuống. Gắp vật dưới cùng thì cả chồng phía trên đi theo. |
| 📤 Báo / 📥 Chờ tín hiệu | Bắt tay giữa các luồng: luồng A "Báo X", luồng B "Chờ X" thì B đứng chờ tới khi A báo. Mỗi lần báo dùng cho đúng một lần chờ. |
| ⏱ Chờ | Thời gian cố định (đóng / mở kẹp...). |

Chèn bước: nút ＋ cuối dòng. Dời bước: giữ ⠿ kéo (chọn nhiều: Ctrl / Shift + click). Xoá nhiều: chọn rồi phím Delete.

## 4. Lặp (nhiều sản phẩm, nhiều tray)

| Cần | Cách làm |
|---|---|
| Robot gắp lần lượt các món trên tray | Bước Gắp món đầu → nút **⟳**. App tìm món cùng loại; còn tray bên dưới thì hỏi gắp hết cả chồng. Tự đặt số vòng của luồng. |
| Điểm robot dời theo món đang gắp | Nút **↔** ở điểm robot (app tự bật cho các điểm quanh chỗ gắp). Dời cả X Y Z, tự tính lại góc khớp. |
| Transfer lấy lần lượt các tấm tray | Bước Gắp tấm trên cùng → **⟳** (lấy chuỗi tray chồng bên dưới). |
| Một bước chỉ chạy ở vài vòng | Ô cuối dòng: mọi vòng · chỉ vòng 1 · trừ vòng 1 · trừ vòng cuối · đầu tray · cuối tray. |
| Đích thay đổi đều mỗi vòng | Ô **đích + [bước] × vòng** (vòng 1: × 0). Vd đặt tray lên chồng ra cao dần: + 25; gắp tray thấp dần: + (−25). |
| Số vòng của một luồng | Ô **Luồng này lặp N vòng**. Luồng bắt tay hai chiều với robot phải lặp cùng số vòng. |

Mẫu bắt tay theo tray (dự án HEE2604-02):
- Transfer: lấy tray → **Báo TransferOut** → … → **Chờ XongTray** (trừ vòng cuối).
- Robot: **Chờ TransferOut** (đầu tray) → gắp → nhấc lên → **Báo XongTray** (cuối tray).

## 5. Kiểm tra

- **Kết quả**: tổng thời gian, thời gian đứng chờ của từng luồng, cảnh báo (luồng kẹt chờ tín hiệu, robot không tới được điểm, trục bị nhiều luồng điều khiển).
- **Quét va chạm** cả chu trình; khi chỉ cần xem chuyển động, tact: tích **Bỏ qua mọi va chạm**.
- Biểu đồ Gantt: mỗi luồng một hàng, vạch sọc đỏ là đứng chờ tín hiệu.
- **Máy quay** (cột phải, dưới biểu đồ): xoay / zoom tới góc muốn, kéo thanh thời gian tới lúc cần, bấm **+ Ghi góc**. Ghi nhiều góc thì khi Chạy và **Xuất video** camera lướt mượt từ góc này sang góc kia. Bỏ tích "Camera theo các góc đã ghi" để tự xoay tay.

## Lỗi hay gặp

| Hiện tượng | Nguyên nhân / cách sửa |
|---|---|
| Vật không đi theo vật bên dưới | Mở app bản cũ (Ctrl + F5). Hoặc app nhận nhầm: Thuộc tính → **Nằm trên** → chọn tay. |
| "Luồng … kẹt ở bước …" | Số lần báo ít hơn số lần chờ: đặt bước chờ "chỉ vòng 1" / "trừ vòng cuối", hoặc cho luồng báo lặp cùng số vòng. |
| "Robot không tới được Pn" | Ngoài tầm với hoặc chạm giới hạn khớp: kiểm giới hạn khớp, đổi hướng tool, hoặc cho trục nâng bù. |
| Phải cuộn ngang bảng bước | Kéo vạch chia bên trái cột phải để rộng ra (bấm đúp: về mặc định). |

## Chống mất việc

- Còn thay đổi chưa "Lưu dự án" mà bấm F5 / Ctrl + F5 / đóng tab: trình duyệt hỏi lại.
- Mỗi phút app tự lưu một bản nháp vào trình duyệt (chỉ khi có thay đổi). Mở lại app sẽ hiện thanh báo **Khôi phục** / **Bỏ nháp**.
- Bản nháp nằm trong trình duyệt của máy đó, không phải file. Vẫn phải **Lưu dự án** ra file `.json` để giữ lâu dài; lưu xong bản nháp tự xoá.

## Chạy trên máy không có mạng

- Dùng `index-offline.html` (khoảng 12 MB): đã gói sẵn three.js và bộ đọc STEP, chỉ cần chép **một file này** cùng file dự án `.json`. Mở bằng Chrome hoặc Edge.
- `index.html` thường nhẹ hơn nhưng cần mạng để tải thư viện từ cdn.jsdelivr.net.
- Sau mỗi lần sửa `index.html`, chạy lại để làm bản offline mới:
  `powershell -ExecutionPolicy Bypass -File build-offline.ps1`
  Thư viện lưu sẵn trong `offline-lib\` nên chạy lại không cần mạng.