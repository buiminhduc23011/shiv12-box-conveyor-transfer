# Hướng dẫn tạo file cài đặt Conv_TF_UI

Thư mục `deploy/` chứa script tạo bộ cài Windows cho ứng dụng WPF `Conv_TF_UI`
bằng **Inno Setup**.

## Yêu cầu

| Công cụ | Yêu cầu |
|---------|---------|
| .NET SDK | 8.0 trở lên |
| Inno Setup | 6.x / 7.x |

## Tạo file cài đặt

Chạy từ thư mục gốc repository:

```powershell
& "C:\Program Files\Inno Setup 7\ISCC.exe" deploy\ScriptSetupApp_UsingInno.iss
```

Hoặc mở `deploy\ScriptSetupApp_UsingInno.iss` bằng **Inno Setup Compiler** rồi nhấn **Compile (F9)**.

Script sẽ tự:

1. Chạy `dotnet publish` cho `Conv_TF_UI\Robot_3_Axis_UI\Conveyer_UI.csproj` ở cấu hình `Release`,
   self-contained `win-x64` (máy đích không cần cài .NET 8).
2. Đóng gói toàn bộ thư mục publish thành file cài đặt.

File cài đặt được tạo tại:

```text
deploy\Output\Conv_TF_UI_Setup_v1.0.0.0.exe
```

## Tăng version

Sửa `<Version>` (và `AssemblyVersion`/`FileVersion` nếu cần) trong `Directory.Build.props`
ở thư mục gốc repository. Tên file cài đặt sẽ tự lấy theo version của `Conv_TF_UI.exe`.

## Cài đặt

Chạy file `.exe` và làm theo hướng dẫn. Bộ cài sẽ:

- Cài ứng dụng vào `%ProgramFiles%\Box Conveyor Transfer UI`
- Tạo shortcut trong Start Menu và Desktop (tùy chọn)
- Tạo mục Uninstall trong Start Menu / Windows Settings

Dữ liệu cấu hình, lịch sử lỗi và SQLite của ứng dụng được lưu tại
`%LOCALAPPDATA%\Conv_TF_UI\conv_tf_ui.db`, không bị xóa khi cập nhật/cài đè.
