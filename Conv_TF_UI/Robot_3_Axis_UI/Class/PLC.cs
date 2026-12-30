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
    public class PLC
    {
        private const int PollIntervalMs = 500;
        private const int ReconnectDelayMs = 1000;
        private const int MBitCount = 53;   // M600..M652
        private const int D39Count = 8;     // D39..D46
        private const int D70Count = 2;     // D70..D71
        private const int IoWordCount = 7;  // 100 bit với D150.0 / D160.0

        // Một batch cố định: DBI tự gom các vùng liền nhau và gửi tối thiểu request.
        private static readonly PlcTagRequest[] PollTags =
        {
            new("m", "M600", PlcDataType.Bool, MBitCount),
            new("d39_46", "D39", PlcDataType.UInt16, D39Count),
            new("d70_71", "D70", PlcDataType.UInt16, D70Count),
            new("d100", "D100", PlcDataType.UInt16),
            new("x", "D150", PlcDataType.UInt16, IoWordCount),
            new("y", "D160", PlcDataType.UInt16, IoWordCount),
        };

        private static readonly Dictionary<string, WriteTarget> WriteTargets = BuildWriteTargets();

        private readonly object _clientLock = new object();
        // DBI client dùng chung 1 kết nối TCP: tuần tự hóa đọc/ghi để không chồng request lên nhau.
        private readonly SemaphoreSlim _ioGate = new SemaphoreSlim(1, 1);
        private CancellationTokenSource _cts;
        private Task _loopTask;
        private MitsubishiClient _client;
        private string _connectedEndpoint;

        public static string Ip_Port_Host;
        public static bool Isconnect = false;
        public static dynamic Data { get; set; }

        public void Start()
        {
            lock (_clientLock)
            {
                if (_loopTask != null && !_loopTask.IsCompleted)
                {
                    return;
                }
                _cts = new CancellationTokenSource();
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
            Isconnect = false;
        }

        /// <summary>Giữ nguyên chữ ký cũ cho các màn hình: nhận JSON dạng {"Tag": value}.</summary>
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
                await _ioGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    foreach (var property in payload.Properties())
                    {
                        if (!WriteTargets.TryGetValue(property.Name, out var target))
                        {
                            Debug.WriteLine("PLC write: không hỗ trợ tag " + property.Name);
                            continue;
                        }

                        MitsubishiClient client = GetConnectedClient();
                        if (client == null)
                        {
                            Debug.WriteLine("PLC write: chưa kết nối PLC, bỏ qua " + property.Name);
                            continue;
                        }

                        var tag = new PlcTagRequest(property.Name, target.Address, target.DataType);
                        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                        PlcWriteResult result;
                        bool boolValue = false;
                        ushort wordValue = 0;

                        if (target.DataType == PlcDataType.Bool)
                        {
                            boolValue = ToBool(property.Value);
                            result = await client.WriteAsync(tag, boolValue, timeout.Token)
                                .ConfigureAwait(false);
                        }
                        else
                        {
                            wordValue = ToUInt16(property.Value);
                            result = await client.WriteAsync(tag, wordValue, timeout.Token)
                                .ConfigureAwait(false);
                        }

                        if (result.IsSuccess)
                        {
                            // Cập nhật cờ IPLC ngay để UI phản hồi không phải chờ vòng poll kế tiếp.
                            if (target.DataType == PlcDataType.Bool)
                            {
                                target.ApplyBool(boolValue);
                            }
                            else
                            {
                                target.ApplyWord(wordValue);
                            }
                        }
                        else
                        {
                            Debug.WriteLine(
                                $"PLC write lỗi tag {property.Name}: {result.Outcome} {result.Error?.Kind} {result.Error?.Message}");
                        }
                    }
                }
                finally
                {
                    _ioGate.Release();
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
                        Isconnect = false;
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
                        Isconnect = true;
                    }
                    else
                    {
                        Isconnect = false;
                        LogBadRead(batch);
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Isconnect = false;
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
            client = new MitsubishiClient(new MitsubishiOptions(new PlcConnectionOptions(host, port))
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

        private static void Apply(BatchReadResult batch)
        {
            var m = (bool[])batch.Results[0].Value;
            var d39 = (ushort[])batch.Results[1].Value;
            var d70 = (ushort[])batch.Results[2].Value;
            var d100 = (ushort)batch.Results[3].Value;
            var xWords = (ushort[])batch.Results[4].Value;
            var yWords = (ushort[])batch.Results[5].Value;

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

            IPLC.Mode_Run_1 = d39[0];
            IPLC.Mode_Run_2 = d39[1];
            IPLC.R_Home_1 = d39[3] != 0;
            IPLC.S_Home_1 = (d39[4] & 1) != 0;
            IPLC.R_Home_2 = d39[5] != 0;
            IPLC.S_Home_2 = (d39[6] & 1) != 0;
            IPLC.S_AM = (d39[7] & 1) != 0;

            IPLC.Ur_Control_1 = d70[0];
            IPLC.Codition_RB1 = d70[1];
            IPLC.List_Error = d100;

            // D150.0,100 / D160.0,100: 100 bit đầu tiên, bit thấp trước trong từng word.
            IPLC.X = UnpackBits(xWords, 100);
            IPLC.Y = UnpackBits(yWords, 100);
        }

        private static bool[] UnpackBits(ushort[] words, int count)
        {
            var bits = new bool[count];
            for (int i = 0; i < count; i++)
            {
                bits[i] = (words[i / 16] & (1 << (i % 16))) != 0;
            }
            return bits;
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
