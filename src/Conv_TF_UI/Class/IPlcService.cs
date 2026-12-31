using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Conv_TF_UI
{
    /// <summary>
    /// Dịch vụ PLC dùng chung cho toàn app, theo mẫu IPlcService của các app pinion:
    /// một instance duy nhất được tạo lúc khởi động (PLC.Instance), mọi màn hình
    /// inject/dùng chung instance đó thay vì tự tạo kết nối riêng.
    /// WriteAsync fail-fast: ném lỗi khi chưa kết nối/tag không hỗ trợ
    /// thay vì bỏ qua âm thầm như Write(string) cũ.
    /// </summary>
    public interface IPlcService
    {
        bool IsConnected { get; }

        /// <summary>Chỉ bắn khi trạng thái kết nối thay đổi (không bắn lặp mỗi vòng poll).</summary>
        event EventHandler<bool> ConnectionChanged;

        /// <summary>Chỉ bắn với danh sách tag vừa thay đổi sau một vòng poll/ghi thành công.</summary>
        event EventHandler<IReadOnlyList<string>> DataUpdated;

        void Start();

        void Stop();

        Task WriteAsync(string tagName, object value, CancellationToken cancellationToken = default);
    }
}
