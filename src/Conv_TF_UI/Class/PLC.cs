using Conv_TF_UI.Class;
using DBI.Drivers.Core;
using DBI.Drivers.Mitsubishi;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Conv_TF_UI
{
    public class IPLC
    {
        public static bool M600 { get; set; }
        public static bool M601 { get; set; }
        public static bool M602 { get; set; }
        public static bool M603 { get; set; }
        public static bool M604 { get; set; }
        public static bool M605 { get; set; }
        public static bool M606 { get; set; }
        public static bool M607 { get; set; }
        public static bool M608 { get; set; }
        public static bool M609 { get; set; }
        public static bool M610 { get; set; }
        public static bool M611 { get; set; }
        public static bool M612 { get; set; }
        public static bool M613 { get; set; }
        public static bool M614 { get; set; }
        public static bool M615 { get; set; }
        public static bool M616 { get; set; }
        public static bool M617 { get; set; }
        public static bool M618 { get; set; }
        public static bool M619 { get; set; }
        public static bool M620 { get; set; }
        public static bool M621 { get; set; }
        public static bool M622 { get; set; }
        public static bool M623 { get; set; }
        public static bool M624 { get; set; }
        public static bool M625 { get; set; }
        public static bool M626 { get; set; }
        public static bool M627 { get; set; }
        public static bool M628 { get; set; }
        public static bool M629 { get; set; }
        public static bool M630 { get; set; }
        public static bool M631 { get; set; }
        public static bool M632 { get; set; }
        public static bool M633 { get; set; }
        public static bool M634 { get; set; }
        public static bool M635 { get; set; }
        public static bool M636 { get; set; }
        public static bool M637 { get; set; }
        public static bool M638 { get; set; }
        public static bool M639 { get; set; }
        public static bool M640 { get; set; }
        public static bool M641 { get; set; }
        public static bool M642 { get; set; }
        public static bool M643 { get; set; }
        public static bool M644 { get; set; }
        public static bool M645 { get; set; }
        public static bool M646 { get; set; }
        public static bool M647 { get; set; }
        public static bool M648 { get; set; }
        public static bool M649 { get; set; }
        public static bool M650 { get; set; }

        public static bool Reset_Error { get; set; }
        public static int Mode_Run_1 { get; set; }
        public static int Mode_Run_2 { get; set; }

        public static bool R_Home_1 { get; set; }
        public static bool S_Home_1 { get; set; }
        public static bool R_Home_2 { get; set; }
        public static bool S_Home_2 { get; set; }

        public static bool S_AM { get; set; }
        public static bool OFF_Buzzer { get; set; }

        public static int Ur_Control_1 { get; set; }
        public static int Codition_RB1 { get; set; }
        public static int List_Error { get; set; }

        public static bool[] X { get; set; } = new bool[100];
        public static bool[] Y { get; set; } = new bool[100];
    }

    /// <summary>
    /// Kết nối trực tiếp PLC Mitsubishi FX3U + FX3U-ENET-ADP qua DBI.Drivers.Mitsubishi
    /// (MC Protocol A-compatible binary 1E TCP).
    /// Thay thế service Node.js trước đây và giữ nguyên các cờ tĩnh trong IPLC cho các màn hình.
    /// </summary>
    public class PLC : IPlcService
    {
        /// <summary>
        /// Instance PLC duy nhất của app (mẫu pinion: PlcService tạo một lần lúc khởi động).
        /// Mọi màn hình dùng PLC.Instance thay vì new PLC() để ghi qua đúng kết nối đã Start().
        /// </summary>
        public static PLC Instance { get; } = new PLC();
        // FX3U-ENET-ADP xử lý qua buffer nối tiếp của PLC nên 150ms (20 request/s) dễ quá tải;
        // 250ms vẫn đủ mượt cho HMI và ổn định hơn khi có thêm lệnh ghi từ nút bấm.
        private const int PollIntervalMs = 250;
        private const int ReconnectDelayMs = 1000;
        // Báo mất kết nối khi lỗi kéo dài quá ngưỡng này, tránh nhấp nháy vì 1 vòng lỗi đơn lẻ.
        private const int ConnectionLossThresholdMs = 500;
        private const int MBitCount = 53;   // M600..M652
        private const int DBlockStart = 39;
        private const int DBlockCount = 62; // D39..D100 (mode, home, robot, error)
        private const int IoBitCount = 64;   // X0..X77 / Y0..Y77 (đánh số bát phân)

        // Đọc trực tiếp thiết bị X/Y của PLC (không đọc qua D300..D313):
        // các thanh ghi D300..D313 trong PLC không được cập nhật liên tục nên màn IO bị đứng.
        // Mỗi vùng X/Y chỉ là 1 request bit 64 point; tổng vòng poll vẫn 4 request.
        private static readonly PlcTagRequest[] PollTags =
        {
            new("m", "M600", PlcDataType.Bool, MBitCount),
            new("d", "D39", PlcDataType.UInt16, DBlockCount),
            new("x", "X0", PlcDataType.Bool, IoBitCount),
            new("y", "Y0", PlcDataType.Bool, IoBitCount),
        };

        private static readonly Dictionary<string, WriteTarget> WriteTargets = BuildWriteTargets();

        // Lấy theo mẫu PlcService của pinion: một instance sở hữu client, các field
        // kết nối là field theo instance nhưng app chỉ dùng PLC.Instance duy nhất.
        private readonly object _clientLock = new object();
        // DBI client dùng chung 1 kết nối TCP: tuần tự hóa đọc/ghi để không chồng request lên nhau.
        private readonly SemaphoreSlim _ioGate = new SemaphoreSlim(1, 1);
        private CancellationTokenSource _cts;
        private Task _loopTask;
        private MitsubishiClient _client;
        private string _connectedEndpoint;
        private DateTime _firstPollFailureUtc = DateTime.MinValue;
        // Giá trị M của vòng poll trước để chỉ bắn DataUpdated với tag thực sự thay đổi.
        private readonly bool[] _lastMBits = new bool[MBitCount];

        public static string Ip_Port_Host;
        public static bool Isconnect = false;
        public static dynamic Data { get; set; }

        public bool IsConnected => Isconnect;

        public event EventHandler<bool> ConnectionChanged;
        public event EventHandler<IReadOnlyList<string>> DataUpdated;

        private void SetConnected(bool connected)
        {
            if (Isconnect == connected)
            {
                return;
            }

            Isconnect = connected;
            try
            {
                ConnectionChanged?.Invoke(this, connected);
            }
            catch (Exception ex)
            {
                // Lỗi từ subscriber UI không được làm hỏng vòng poll PLC.
                Debug.WriteLine("PLC ConnectionChanged handler error: " + ex.Message);
            }
        }

        private void ReportPollSuccess()
        {
            _firstPollFailureUtc = DateTime.MinValue;
            SetConnected(true);
        }

        private void ReportPollFailure()
        {
            DateTime now = DateTime.UtcNow;
            if (_firstPollFailureUtc == DateTime.MinValue)
            {
                _firstPollFailureUtc = now;
            }

            // Chỉ báo mất kết nối khi lỗi kéo dài, để một lệnh ghi/nhiễu đơn lẻ
            // không làm banner "Mất kết nối PLC" nhấp nháy.
            if ((now - _firstPollFailureUtc).TotalMilliseconds >= ConnectionLossThresholdMs)
            {
                SetConnected(false);
            }
        }

        private void RaiseDataUpdated(IReadOnlyList<string> tags)
        {
            try
            {
                DataUpdated?.Invoke(this, tags);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("PLC DataUpdated handler error: " + ex.Message);
            }
        }

        public void Start()
        {
            lock (_clientLock)
            {
                if (_loopTask != null && !_loopTask.IsCompleted)
                {
                    return;
                }
                _cts = new CancellationTokenSource();
                _firstPollFailureUtc = DateTime.MinValue;
                var token = _cts.Token;
                _loopTask = Task.Run(() => PollLoopAsync(token));
            }
        }

        public void Stop()
        {
            CancellationTokenSource cts;
            Task loop;
            MitsubishiClient client;

            lock (_clientLock)
            {
                cts = _cts;
                _cts = null;
                loop = _loopTask;
                _loopTask = null;
                client = _client;
                _client = null;
                _connectedEndpoint = null;
            }

            cts?.Cancel();
            try
            {
                loop?.Wait(TimeSpan.FromSeconds(2));
            }
            catch
            {
                // Bỏ qua lỗi khi đóng app.
            }

            bool gateTaken = false;
            try
            {
                gateTaken = _ioGate.Wait(TimeSpan.FromSeconds(2));
            }
            catch
            {
                // Bỏ qua.
            }

            try
            {
                DisposeClient(client);
            }
            finally
            {
                if (gateTaken)
                {
                    _ioGate.Release();
                }
            }

            cts?.Dispose();
            SetConnected(false);
        }

        /// <summary>
        /// Ghi một tag xuống PLC (mẫu WriteAsync của pinion): fail-fast, ném
        /// InvalidOperationException khi chưa kết nối và ArgumentException khi tag không hỗ trợ,
        /// để nơi gọi chủ động xử lý thay vì bị nuốt âm thầm.
        /// </summary>
        public async Task WriteAsync(string tagName, object value, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(tagName))
            {
                throw new ArgumentException("Tag name is required.", nameof(tagName));
            }

            if (!WriteTargets.TryGetValue(tagName, out var target))
            {
                throw new ArgumentException($"Unknown PLC tag: {tagName}", nameof(tagName));
            }

            JToken token = value as JToken ?? JToken.FromObject(value);
            bool boolValue = false;
            ushort wordValue = 0;
            if (target.DataType == PlcDataType.Bool)
            {
                boolValue = ToBool(token);
            }
            else
            {
                wordValue = ToUInt16(token);
            }

            bool applied = false;
            await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var tag = new PlcTagRequest(tagName, target.Address, target.DataType);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));

                // Lệnh ghi là giá trị tuyệt đối (set bit / set word) nên thử lại 1 lần sau khi
                // làm mới phiên là an toàn, kể cả khi PLC đã nhận lệnh lần trước.
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    MitsubishiClient client = await GetWritableClientUnderGateAsync(timeout.Token).ConfigureAwait(false);
                    if (client == null)
                    {
                        throw new InvalidOperationException("PLC is not connected.");
                    }

                    PlcWriteResult result = target.DataType == PlcDataType.Bool
                        ? await client.WriteAsync(tag, boolValue, timeout.Token).ConfigureAwait(false)
                        : await client.WriteAsync(tag, wordValue, timeout.Token).ConfigureAwait(false);

                    if (result.IsSuccess)
                    {
                        if (target.DataType == PlcDataType.Bool)
                        {
                            target.ApplyBool(boolValue);
                        }
                        else
                        {
                            target.ApplyWord(wordValue);
                        }

                        applied = true;
                        break;
                    }

                    if (attempt == 0 && IsSessionFault(result.Error))
                    {
                        // Phiên TCP cũ đã hỏng (timeout/transport/frame): bỏ client và thử lại
                        // trên phiên mới thay vì để nút bấm thất bại âm thầm.
                        await ResetClientAsync().ConfigureAwait(false);
                        continue;
                    }

                    throw new InvalidOperationException(
                        $"PLC write failed for tag {tagName}: {result.Outcome} {result.Error?.Kind} {result.Error?.Message}");
                }
            }
            finally
            {
                _ioGate.Release();
            }

            // Báo sau khi đã nhả _ioGate để subscriber UI không thể chặn vòng poll.
            if (applied)
            {
                RaiseDataUpdated(new[] { tagName });
            }
        }

        private async Task<MitsubishiClient> GetWritableClientUnderGateAsync(CancellationToken cancellationToken)
        {
            MitsubishiClient client = GetConnectedClient();
            if (client != null)
            {
                return client;
            }

            if (!TryGetEndpoint(out string host, out int port))
            {
                return null;
            }

            string endpoint = host + ":" + port;
            client = await GetOrCreateClientAsync(host, port, endpoint).ConfigureAwait(false);
            if (client.State == PlcConnectionState.Disconnected)
            {
                await client.ConnectAsync(cancellationToken).ConfigureAwait(false);
            }

            return client.State == PlcConnectionState.Open || client.State == PlcConnectionState.Communicating
                ? client
                : null;
        }

        private static bool IsSessionFault(PlcError error)
        {
            if (error == null)
            {
                return false;
            }

            return error.Kind is PlcErrorKind.Transport or PlcErrorKind.Timeout
                or PlcErrorKind.Frame or PlcErrorKind.Disconnected
                or PlcErrorKind.Cancelled or PlcErrorKind.Disposed;
        }

        private static bool HasSessionFault(BatchReadResult batch)
        {
            foreach (var item in batch.Results)
            {
                if (!item.IsGood && IsSessionFault(item.Error))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Giữ nguyên chữ ký cũ cho các màn hình: nhận JSON dạng {"Tag": value}.
        /// Shim trên WriteAsync: lỗi chỉ ghi Debug như hành vi cũ để không phá UI thread.
        /// </summary>
        public void Write(string jsonData)
        {
            _ = WriteCoreAsync(jsonData);
        }

        private async Task WriteCoreAsync(string jsonData)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(jsonData))
                {
                    return;
                }

                var payload = JObject.Parse(jsonData);
                foreach (var property in payload.Properties())
                {
                    try
                    {
                        await WriteAsync(property.Name, property.Value).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"PLC write lỗi tag {property.Name}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("PLC write exception: " + ex.Message);
            }
        }

        private async Task PollLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (!TryGetEndpoint(out var host, out var port))
                    {
                        ReportPollFailure();
                        await Task.Delay(ReconnectDelayMs, ct).ConfigureAwait(false);
                        continue;
                    }

                    string endpoint = host + ":" + port;
                    Ip_Port_Host = endpoint;

                    BatchReadResult batch;
                    await _ioGate.WaitAsync(ct).ConfigureAwait(false);
                    try
                    {
                        MitsubishiClient client = await GetOrCreateClientAsync(host, port, endpoint).ConfigureAwait(false);
                        if (client.State == PlcConnectionState.Disconnected)
                        {
                            await client.ConnectAsync(ct).ConfigureAwait(false);
                        }

                        batch = await client.ReadManyAsync(PollTags, ct).ConfigureAwait(false);
                    }
                    finally
                    {
                        _ioGate.Release();
                    }

                    if (batch.IsGood)
                    {
                        Apply(batch);
                        ReportPollSuccess();
                    }
                    else
                    {
                        ReportPollFailure();
                        LogBadRead(batch);
                        if (HasSessionFault(batch))
                        {
                            // Phiên đang hỏng: bỏ ngay để vòng sau tạo kết nối mới thay vì
                            // đọc lặp lại trên stream đã chết.
                            await _ioGate.WaitAsync(ct).ConfigureAwait(false);
                            try
                            {
                                await ResetClientAsync().ConfigureAwait(false);
                            }
                            finally
                            {
                                _ioGate.Release();
                            }
                        }
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    ReportPollFailure();
                    Debug.WriteLine("PLC poll error: " + ex.Message);
                    await _ioGate.WaitAsync().ConfigureAwait(false);
                    try
                    {
                        await ResetClientAsync().ConfigureAwait(false);
                    }
                    finally
                    {
                        _ioGate.Release();
                    }
                    try
                    {
                        await Task.Delay(ReconnectDelayMs, ct).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }

                try
                {
                    await Task.Delay(PollIntervalMs, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private bool TryGetEndpoint(out string host, out int port)
        {
            host = Common.IP_PLC;
            port = Common.Port_PLC;
            return !string.IsNullOrWhiteSpace(host) && port >= 1 && port <= 65535;
        }

        private async Task<MitsubishiClient> GetOrCreateClientAsync(string host, int port, string endpoint)
        {
            MitsubishiClient oldClient = null;
            MitsubishiClient client;

            lock (_clientLock)
            {
                if (_client != null && _connectedEndpoint == endpoint &&
                    _client.State != PlcConnectionState.Disposed)
                {
                    return _client;
                }

                oldClient = _client;
                _client = null;
                _connectedEndpoint = null;
            }

            if (oldClient != null)
            {
                try
                {
                    await oldClient.DisposeAsync().ConfigureAwait(false);
                }
                catch
                {
                    // Client cũ đã lỗi hoặc đã đóng.
                }
            }

            // PLC thực tế: FX3U + FX3U-ENET-ADP (MC Protocol A-compatible binary 1E TCP).
            // Đặt timeout/reconnect rõ ràng thay vì phụ thuộc mặc định của driver:
            // - read retry 1 lần để chịu được 1 gói/nhiễu đơn lẻ trên cáp Ethernet;
            // - write luôn 1 lần gửi, retry do WriteAsync của app xử lý sau khi làm mới phiên.
            client = new MitsubishiClient(new MitsubishiOptions(new PlcConnectionOptions(host, port)
            {
                ConnectTimeout = TimeSpan.FromSeconds(3),
                TransactionTimeout = TimeSpan.FromSeconds(3),
                ReadRetries = 1,
                RetryDelay = TimeSpan.FromMilliseconds(80),
            })
            {
                Model = MitsubishiModel.Fx3UEnetAdp,
            });

            lock (_clientLock)
            {
                _client = client;
                _connectedEndpoint = endpoint;
            }

            return client;
        }

        private async Task ResetClientAsync()
        {
            MitsubishiClient client;
            lock (_clientLock)
            {
                client = _client;
                _client = null;
                _connectedEndpoint = null;
            }

            if (client != null)
            {
                try
                {
                    await client.DisposeAsync().ConfigureAwait(false);
                }
                catch
                {
                    // Bỏ qua lỗi đóng phiên cũ.
                }
            }
        }

        private MitsubishiClient GetConnectedClient()
        {
            lock (_clientLock)
            {
                if (_client == null)
                {
                    return null;
                }

                PlcConnectionState state = _client.State;
                return state == PlcConnectionState.Open || state == PlcConnectionState.Communicating
                    ? _client
                    : null;
            }
        }

        private static void DisposeClient(MitsubishiClient client)
        {
            if (client == null)
            {
                return;
            }

            try
            {
                client.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(2));
            }
            catch
            {
                // Bỏ qua lỗi khi đóng app.
            }
        }

        private static void LogBadRead(BatchReadResult batch)
        {
            foreach (var item in batch.Results)
            {
                if (!item.IsGood)
                {
                    Debug.WriteLine($"PLC read lỗi tag {item.Id}: {item.Error?.Kind} {item.Error?.Message}");
                    break;
                }
            }
        }

        private void Apply(BatchReadResult batch)
        {
            var m = (bool[])batch.Results[0].Value;
            var d = (ushort[])batch.Results[1].Value;
            var xRead = (bool[])batch.Results[2].Value;
            var yRead = (bool[])batch.Results[3].Value;

            // Diff với vòng poll trước (mẫu ApplySnapshot của pinion): chỉ báo
            // DataUpdated với các bit M thực sự thay đổi để màn hình khỏi refresh thừa.
            List<string> changedTags = null;
            for (int i = 0; i < m.Length && i < _lastMBits.Length; i++)
            {
                if (m[i] == _lastMBits[i])
                {
                    continue;
                }

                changedTags ??= new List<string>();
                changedTags.Add(i == 51 ? "Reset_Error" : i == 52 ? "OFF_Buzzer" : "M" + (600 + i));
            }
            Array.Copy(m, _lastMBits, Math.Min(m.Length, _lastMBits.Length));

            IPLC.M600 = m[0];
            IPLC.M601 = m[1];
            IPLC.M602 = m[2];
            IPLC.M603 = m[3];
            IPLC.M604 = m[4];
            IPLC.M605 = m[5];
            IPLC.M606 = m[6];
            IPLC.M607 = m[7];
            IPLC.M608 = m[8];
            IPLC.M609 = m[9];
            IPLC.M610 = m[10];
            IPLC.M611 = m[11];
            IPLC.M612 = m[12];
            IPLC.M613 = m[13];
            IPLC.M614 = m[14];
            IPLC.M615 = m[15];
            IPLC.M616 = m[16];
            IPLC.M617 = m[17];
            IPLC.M618 = m[18];
            IPLC.M619 = m[19];
            IPLC.M620 = m[20];
            IPLC.M621 = m[21];
            IPLC.M622 = m[22];
            IPLC.M623 = m[23];
            IPLC.M624 = m[24];
            IPLC.M625 = m[25];
            IPLC.M626 = m[26];
            IPLC.M627 = m[27];
            IPLC.M628 = m[28];
            IPLC.M629 = m[29];
            IPLC.M630 = m[30];
            IPLC.M631 = m[31];
            IPLC.M632 = m[32];
            IPLC.M633 = m[33];
            IPLC.M634 = m[34];
            IPLC.M635 = m[35];
            IPLC.M636 = m[36];
            IPLC.M637 = m[37];
            IPLC.M638 = m[38];
            IPLC.M639 = m[39];
            IPLC.M640 = m[40];
            IPLC.M641 = m[41];
            IPLC.M642 = m[42];
            IPLC.M643 = m[43];
            IPLC.M644 = m[44];
            IPLC.M645 = m[45];
            IPLC.M646 = m[46];
            IPLC.M647 = m[47];
            IPLC.M648 = m[48];
            IPLC.M649 = m[49];
            IPLC.M650 = m[50];
            IPLC.Reset_Error = m[51];
            IPLC.OFF_Buzzer = m[52];

            IPLC.Mode_Run_1 = d[DIndex(39)];
            IPLC.Mode_Run_2 = d[DIndex(40)];
            IPLC.R_Home_1 = d[DIndex(42)] != 0;
            IPLC.S_Home_1 = (d[DIndex(43)] & 1) != 0;
            IPLC.R_Home_2 = d[DIndex(44)] != 0;
            IPLC.S_Home_2 = (d[DIndex(45)] & 1) != 0;
            IPLC.S_AM = (d[DIndex(46)] & 1) != 0;

            IPLC.Ur_Control_1 = d[DIndex(70)];
            IPLC.Codition_RB1 = d[DIndex(71)];
            IPLC.List_Error = d[DIndex(100)];

            // IPLC.X[i] tương ứng X0, X1..X7, X10..X17.. (đúng thứ tự bát phân của PLC).
            var x = new bool[100];
            var y = new bool[100];
            CopyIoBits(xRead, x);
            CopyIoBits(yRead, y);
            if (!SameBits(IPLC.X, x) || !SameBits(IPLC.Y, y))
            {
                IPLC.X = x;
                IPLC.Y = y;
                changedTags ??= new List<string>();
                changedTags.Add("X");
                changedTags.Add("Y");
            }

            if (changedTags != null && changedTags.Count > 0)
            {
                RaiseDataUpdated(changedTags);
            }
        }

        private static int DIndex(int address)
        {
            return address - DBlockStart;
        }

        private static void CopyIoBits(bool[] source, bool[] target)
        {
            if (source == null)
            {
                return;
            }

            int count = Math.Min(source.Length, Math.Min(target.Length, IoBitCount));
            Array.Copy(source, target, count);
        }

        private static bool SameBits(bool[] a, bool[] b)
        {
            if (a == null || a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static Dictionary<string, WriteTarget> BuildWriteTargets()
        {
            Action<bool>[] mSetters =
            {
                v => IPLC.M600 = v, v => IPLC.M601 = v, v => IPLC.M602 = v, v => IPLC.M603 = v,
                v => IPLC.M604 = v, v => IPLC.M605 = v, v => IPLC.M606 = v, v => IPLC.M607 = v,
                v => IPLC.M608 = v, v => IPLC.M609 = v, v => IPLC.M610 = v, v => IPLC.M611 = v,
                v => IPLC.M612 = v, v => IPLC.M613 = v, v => IPLC.M614 = v, v => IPLC.M615 = v,
                v => IPLC.M616 = v, v => IPLC.M617 = v, v => IPLC.M618 = v, v => IPLC.M619 = v,
                v => IPLC.M620 = v, v => IPLC.M621 = v, v => IPLC.M622 = v, v => IPLC.M623 = v,
                v => IPLC.M624 = v, v => IPLC.M625 = v, v => IPLC.M626 = v, v => IPLC.M627 = v,
                v => IPLC.M628 = v, v => IPLC.M629 = v, v => IPLC.M630 = v, v => IPLC.M631 = v,
                v => IPLC.M632 = v, v => IPLC.M633 = v, v => IPLC.M634 = v, v => IPLC.M635 = v,
                v => IPLC.M636 = v, v => IPLC.M637 = v, v => IPLC.M638 = v, v => IPLC.M639 = v,
                v => IPLC.M640 = v, v => IPLC.M641 = v, v => IPLC.M642 = v, v => IPLC.M643 = v,
                v => IPLC.M644 = v, v => IPLC.M645 = v, v => IPLC.M646 = v, v => IPLC.M647 = v,
                v => IPLC.M648 = v, v => IPLC.M649 = v, v => IPLC.M650 = v
            };

            var targets = new Dictionary<string, WriteTarget>(StringComparer.Ordinal)
            {
                { "Reset_Error", new WriteTarget("M651", PlcDataType.Bool, v => IPLC.Reset_Error = v) },
                { "Mode_Run_1", new WriteTarget("D39", PlcDataType.UInt16, applyWord: v => IPLC.Mode_Run_1 = v) },
                { "Mode_Run_2", new WriteTarget("D40", PlcDataType.UInt16, applyWord: v => IPLC.Mode_Run_2 = v) },
                { "R_Home_1", new WriteTarget("D42", PlcDataType.UInt16, applyWord: v => IPLC.R_Home_1 = v != 0) },
                { "R_Home_2", new WriteTarget("D44", PlcDataType.UInt16, applyWord: v => IPLC.R_Home_2 = v != 0) },
                { "OFF_Buzzer", new WriteTarget("M652", PlcDataType.Bool, v => IPLC.OFF_Buzzer = v) },
                { "Ur_Control_1", new WriteTarget("D70", PlcDataType.UInt16, applyWord: v => IPLC.Ur_Control_1 = v) },
                { "Codition_RB1", new WriteTarget("D71", PlcDataType.UInt16, applyWord: v => IPLC.Codition_RB1 = v) },
                { "List_Error", new WriteTarget("D100", PlcDataType.UInt16, applyWord: v => IPLC.List_Error = v) },
            };

            for (int i = 0; i < mSetters.Length; i++)
            {
                int address = 600 + i;
                targets["M" + address] = new WriteTarget("M" + address, PlcDataType.Bool, mSetters[i]);
            }

            return targets;
        }

        private static bool ToBool(JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Boolean:
                    return token.Value<bool>();
                case JTokenType.Integer:
                    return token.Value<long>() != 0;
                case JTokenType.String:
                    string text = token.Value<string>();
                    if (bool.TryParse(text, out bool parsed))
                    {
                        return parsed;
                    }
                    if (long.TryParse(text, out long number))
                    {
                        return number != 0;
                    }
                    break;
            }

            throw new FormatException("Giá trị không phải bool: " + token);
        }

        private static ushort ToUInt16(JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Boolean:
                    return token.Value<bool>() ? (ushort)1 : (ushort)0;
                case JTokenType.Integer:
                    long integer = token.Value<long>();
                    if (integer < 0 || integer > ushort.MaxValue)
                    {
                        throw new ArgumentOutOfRangeException(nameof(token), "Giá trị vượt quá 0..65535.");
                    }
                    return (ushort)integer;
                case JTokenType.Float:
                    double number = token.Value<double>();
                    if (double.IsNaN(number) || number < 0 || number > ushort.MaxValue)
                    {
                        throw new ArgumentOutOfRangeException(nameof(token), "Giá trị vượt quá 0..65535.");
                    }
                    return (ushort)Math.Round(number);
                case JTokenType.String:
                    if (ushort.TryParse(token.Value<string>(), out ushort parsed))
                    {
                        return parsed;
                    }
                    break;
            }

            throw new FormatException("Giá trị không phải số nguyên 0..65535: " + token);
        }

        private readonly struct WriteTarget
        {
            private readonly Action<bool> _applyBool;
            private readonly Action<ushort> _applyWord;

            public WriteTarget(string address, PlcDataType dataType, Action<bool> applyBool = null, Action<ushort> applyWord = null)
            {
                Address = address;
                DataType = dataType;
                _applyBool = applyBool;
                _applyWord = applyWord;
            }

            public string Address { get; }
            public PlcDataType DataType { get; }

            public void ApplyBool(bool value)
            {
                _applyBool?.Invoke(value);
            }

            public void ApplyWord(ushort value)
            {
                _applyWord?.Invoke(value);
            }
        }
    }
}
