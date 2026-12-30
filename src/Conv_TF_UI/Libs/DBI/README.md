# DBI.Drivers (vendored DLLs)

Các DLL này được build từ nguồn DBI.Drivers để app kết nối trực tiếp PLC Mitsubishi
qua MC Protocol (1E binary TCP) và robot UR qua Modbus TCP, không cần service Node.js trung gian.

- Nguồn: https://github.com/buiminhduc23011/DBI.Drivers
- Commit build: `cc75a33b16b02860a28c0417908caffbafe5606b`
- Cấu hình: `Release`, `net8.0`
- Module dùng: `DBI.Drivers.Core`, `DBI.Drivers.McProtocol`, `DBI.Drivers.Mitsubishi`, `DBI.Drivers.Modbus`

## Cập nhật DLL

```powershell
git clone https://github.com/buiminhduc23011/DBI.Drivers.git C:\Temp\DBI.Drivers
dotnet build C:\Temp\DBI.Drivers\DBI.Drivers.Mitsubishi\DBI.Drivers.Mitsubishi.csproj -c Release
dotnet build C:\Temp\DBI.Drivers\DBI.Drivers.Modbus\DBI.Drivers.Modbus.csproj -c Release
Copy-Item C:\Temp\DBI.Drivers\DBI.Drivers.Core\bin\Release\net8.0\DBI.Drivers.Core.dll .
Copy-Item C:\Temp\DBI.Drivers\DBI.Drivers.McProtocol\bin\Release\net8.0\DBI.Drivers.McProtocol.dll .
Copy-Item C:\Temp\DBI.Drivers\DBI.Drivers.Mitsubishi\bin\Release\net8.0\DBI.Drivers.Mitsubishi.dll .
Copy-Item C:\Temp\DBI.Drivers\DBI.Drivers.Modbus\bin\Release\net8.0\DBI.Drivers.Modbus.dll .
```

Sau khi cập nhật, ghi lại commit mới ở trên và build lại app.
