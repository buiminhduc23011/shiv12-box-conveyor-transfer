# Conv_TF_UI — Box Conveyor Transfer

Ứng dụng WPF điều khiển băng tải, kết nối trực tiếp PLC **Mitsubishi FX3U + FX3U-ENET-ADP**
bằng thư viện **DBI.Drivers** (`DBI.Drivers.Core` + `DBI.Drivers.McProtocol` + `DBI.Drivers.Mitsubishi`,
MC Protocol A-compatible binary 1E TCP). Service Node.js `Server_PLC` cũ đã được loại bỏ.

## Kiến trúc

- `Conv_TF_UI/Robot_3_Axis_UI`: ứng dụng WPF, target `net8.0-windows`.
- `Conv_TF_UI/Robot_3_Axis_UI/Class/PLC.cs`: vòng poll 500 ms đọc/ghi PLC trực tiếp qua
  `MitsubishiClient` với profile `MitsubishiModel.Fx3UEnetAdp` (MC Protocol 1E binary TCP),
  tự kết nối lại khi mất kết nối và giữ nguyên các cờ tĩnh `IPLC` cho các màn hình.
- `Conv_TF_UI/Robot_3_Axis_UI/Libs/DBI`: DLL DBI được build từ
  <https://github.com/buiminhduc23011/DBI.Drivers> (xem `Libs/DBI/README.md`).
- `Class/AppDatabase.cs`: toàn bộ dữ liệu cục bộ lưu trong SQLite tại
  `%LOCALAPPDATA%\Conv_TF_UI\conv_tf_ui.db` (có thể đổi thư mục bằng biến môi trường
  `CONV_TF_UI_DATA_DIR`).

## Lưu trữ SQLite

Các bảng trong `conv_tf_ui.db`:

| Bảng | Dữ liệu |
| --- | --- |
| `settings` | Cấu hình Robot/QR/PLC/Server (thay cho `scnn.ini`) |
| `error_catalog` | Danh sách mô tả lỗi (thay cho `List_Error.ini`) |
| `error_history` | Lịch sử lỗi hiển thị ở màn hình History (thay cho `History.json`) |
| `box_logs` | Log thùng quét QR cụm 1/2 (thay cho `BoxC1.log`, `BoxC2.log`) |

Lần chạy đầu tiên của bản mới sẽ tự động import các file cũ nằm cạnh app (nếu có) vào SQLite
một lần duy nhất; sau đó app chỉ đọc/ghi SQLite. Có thể xóa các file cũ sau khi kiểm tra dữ liệu.

## Cấu hình

Cấu hình được nhập trực tiếp trong màn hình **Setting** rồi bấm **Save** (ghi vào bảng `settings`).
Nếu nâng cấp từ bản cũ còn file `scnn.ini`, app sẽ tự import lần đầu. Các khóa cấu hình:

```json
{
  "Port_QR_1": "COM3",
  "IP_Robot_1": "192.168.1.10",
  "Port_Port_1": "502",
  "IDUR1": "UR1",
  "Port_QR_2": "COM4",
  "IP_Robot_2": "192.168.1.11",
  "Port_Port_2": "502",
  "IDUR2": "UR2",
  "IP_PLC": "192.168.1.101",
  "Port_PLC": "5002",
  "IP_Server": "192.168.1.50",
  "Port_Server": "3000"
}
```

> **Lưu ý khi nâng cấp từ bản cũ:** trước đây `IP_PLC` / `Port_PLC` là địa chỉ của service
> Node.js trung gian (ví dụ `...:8080`). Nay đây là địa chỉ PLC thật (IP/port MC Protocol của
> FX3U-ENET-ADP). Hãy nhập đúng IP/port PLC trong màn hình **Setting** rồi bấm **Save**.

## Build và chạy

Yêu cầu: .NET 8 SDK (hoặc mới hơn) trên Windows.

```powershell
dotnet build Conv_TF_UI\Conv_TF_UI.sln -c Release
.\Conv_TF_UI\Robot_3_Axis_UI\bin\Release\net8.0-windows\Conv_TF_UI.exe
```

Chạy thử không cần PLC thật: có thể dùng simulator 1E loopback theo contract test
`tests/DBI.Drivers.Tests/Contract/Fx3uContract.cs` trong repo DBI.Drivers.

## Ánh xạ PLC

| Dữ liệu | Địa chỉ | Kiểu |
| --- | --- | --- |
| `M600`..`M650` | `M600`..`M650` | bit |
| `Reset_Error` / `OFF_Buzzer` | `M651` / `M652` | bit |
| `Mode_Run_1` / `Mode_Run_2` | `D39` / `D40` | word |
| `R_Home_1` / `R_Home_2` | `D42` / `D44` | word (khác 0 = true) |
| `S_Home_1` / `S_Home_2` / `S_AM` | `D43.0` / `D45.0` / `D46.0` | bit 0 của word |
| `Ur_Control_1` / `Codition_RB1` | `D70` / `D71` | word |
| `List_Error` | `D100` | word |
| `X[0..99]` / `Y[0..99]` | `D150..D156` / `D160..D166` | 100 bit, bit thấp trước |

DBI không cho đọc/ghi trực tiếp bit trên vùng `D`, nên `S_Home_1`, `S_Home_2`, `S_AM` được tách
từ bit 0 của word tương ứng, còn `X`/`Y` được đọc 7 word và tách thành 100 bit trong `PLC.cs`.
