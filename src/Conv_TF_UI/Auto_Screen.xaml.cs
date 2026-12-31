using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Conv_TF_UI.Class;
using Newtonsoft.Json;

namespace Conv_TF_UI
{
    /// <summary>
    /// Interaction logic for Auto_Screen.xaml
    /// </summary>
    public class Box
    {
        public int STT { get; set; }
        public string BoxID { get; set; }
        public string Time { get; set; }
        public string Date { get; set; }
    }
    public class BoxLog
    {
        public string BoxID { get; set; }
        public string Time { get; set; }
        public string Date { get; set; }
    }

    public partial class Auto_Screen : UserControl
    {
        private DispatcherTimer timer;
        PLC plc = PLC.Instance;
        private int _recentVersion1;
        private int _recentVersion2;

        // Bảng màu công nghiệp, freeze sẵn để tick 200ms không cấp phát lại.
        private static readonly Brush StatusOkBrush = Freeze(76, 195, 138);
        private static readonly Brush StatusBadBrush = Freeze(240, 122, 114);
        private static readonly Brush StatusWarnBrush = Freeze(232, 185, 92);
        private static readonly Brush StatusIdleBrush = Freeze(157, 177, 196);

        private static Brush Freeze(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static void SetText(TextBlock textBlock, string text, Brush brush)
        {
            if (!string.Equals(textBlock.Text, text, StringComparison.Ordinal))
            {
                textBlock.Text = text;
            }
            if (brush != null && !ReferenceEquals(textBlock.Foreground, brush))
            {
                textBlock.Foreground = brush;
            }
        }

        private static void SetBackground(Border border, Brush brush)
        {
            if (!ReferenceEquals(border.Background, brush))
            {
                border.Background = brush;
            }
        }

        private static void SetTile(Border accentBar, TextBlock textBlock, string text, Brush stateBrush)
        {
            SetBackground(accentBar, stateBrush);
            SetText(textBlock, text, stateBrush);
        }

        public Auto_Screen()
        {
            InitializeComponent();
            Loaded += loaded;
            Unloaded += unloaded;
        }

        private void unloaded(object sender, RoutedEventArgs e)
        {
            timer?.Stop();
        }

        private void loaded(object sender, RoutedEventArgs e)
        {
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(200);
            timer.Tick += Timer_Tick;
            timer.Start();

            _ = LoadRecentBoxesAsync(1);
            _ = LoadRecentBoxesAsync(2);
        }

        // DispatcherTimer đã chạy trên UI thread: không Dispatcher.Invoke và không Thread.Sleep ở đây.
        private void Timer_Tick(object sender, EventArgs e)
        {
            if (!IsLoaded || !IsVisible)
            {
                return;
            }

            try
            {
                Update_Status();

                string qr1 = Common.DataQR1_ ?? string.Empty;
                string qr2 = Common.DataQR2_ ?? string.Empty;
                if (txb_Qr1.Text != qr1) txb_Qr1.Text = qr1;
                if (txb_Qr2.Text != qr2) txb_Qr2.Text = qr2;
            }
            catch
            {
            }
        }

        private void Update_Status()
        {
            bool plcOn = PLC.Isconnect;
            UpdateLine(1, plcOn, MainWindow.Ur1_Connected);
            UpdateLine(2, plcOn, MainWindow.Ur2_Connected);
        }

        private void UpdateLine(int line, bool plcOn, bool urOn)
        {
            bool isLine1 = line == 1;
            bool home = isLine1 ? IPLC.S_Home_1 : IPLC.S_Home_2;
            bool homeReq = isLine1 ? IPLC.R_Home_1 : IPLC.R_Home_2;
            bool allow = IPLC.Codition_RB1 != 0;
            int control = IPLC.Ur_Control_1;
            int plcMode = isLine1 ? IPLC.Mode_Run_1 : IPLC.Mode_Run_2;
            string modeText = plcOn ? (plcMode == 1 ? "HÀNG 2 TẤM" : "HÀNG 1 TẤM") : "--";
            SetText(isLine1 ? tb_LineMode1 : tb_LineMode2, modeText, null);

            if (isLine1)
            {
                SetTile(ac_UrConn1, tb_UrConn1, urOn ? "ĐÃ KẾT NỐI" : "MẤT KẾT NỐI", urOn ? StatusOkBrush : StatusBadBrush);
                SetTile(ac_Allow1, tb_Allow1, !plcOn ? "--" : allow ? "SẴN SÀNG" : "CHƯA SẴN SÀNG", !plcOn ? StatusIdleBrush : allow ? StatusOkBrush : StatusWarnBrush);
                SetTile(ac_Req1, tb_Req1, !plcOn ? "--" : ControlText(control), !plcOn ? StatusIdleBrush : control == 0 ? StatusIdleBrush : StatusWarnBrush);
                SetTile(ac_Home1, tb_Home1, !plcOn ? "--" : home ? "ĐÃ VỀ GỐC" : homeReq ? "ĐANG VỀ GỐC" : "CHƯA VỀ GỐC",
                    !plcOn ? StatusIdleBrush : home ? StatusOkBrush : homeReq ? StatusWarnBrush : StatusBadBrush);
            }
            else
            {
                SetTile(ac_UrConn2, tb_UrConn2, urOn ? "ĐÃ KẾT NỐI" : "MẤT KẾT NỐI", urOn ? StatusOkBrush : StatusBadBrush);
                SetTile(ac_Allow2, tb_Allow2, !plcOn ? "--" : allow ? "SẴN SÀNG" : "CHƯA SẴN SÀNG", !plcOn ? StatusIdleBrush : allow ? StatusOkBrush : StatusWarnBrush);
                SetTile(ac_Req2, tb_Req2, !plcOn ? "--" : ControlText(control), !plcOn ? StatusIdleBrush : control == 0 ? StatusIdleBrush : StatusWarnBrush);
                SetTile(ac_Home2, tb_Home2, !plcOn ? "--" : home ? "ĐÃ VỀ GỐC" : homeReq ? "ĐANG VỀ GỐC" : "CHƯA VỀ GỐC",
                    !plcOn ? StatusIdleBrush : home ? StatusOkBrush : homeReq ? StatusWarnBrush : StatusBadBrush);
            }
        }

        private static string ControlText(int value)
        {
            switch (value)
            {
                case 0: return "KHÔNG YÊU CẦU";
                case 1: return "THAY TẤM";
                case 2: return "THAY THÙNG";
                case 3: return "RESET HÀNG";
                default: return "MÃ " + value;
            }
        }

        private void bt_Origin_Cum1_Click(object sender, RoutedEventArgs e)
        {
            var data = new Dictionary<string, object>
            {
                { "R_Home_1", 1 }
            };
            string jsonData = JsonConvert.SerializeObject(data);
            plc.Write(jsonData);
        }

        private void bt_Origin_Cum2_Click(object sender, RoutedEventArgs e)
        {
            var data = new Dictionary<string, object>
            {
                { "R_Home_2", 1 }
            };
            string jsonData = JsonConvert.SerializeObject(data);
            plc.Write(jsonData);
        }

        private void txb_Qr1_TextChanged(object sender, TextChangedEventArgs e)
        {
            RecordBoxScan(1, txb_Qr1.Text);
        }

        private void txb_Qr2_TextChanged(object sender, TextChangedEventArgs e)
        {
            RecordBoxScan(2, txb_Qr2.Text);
        }

        private void RecordBoxScan(int lineNo, string boxId)
        {
            _ = RecordBoxScanAsync(lineNo, boxId);
        }

        private async Task RecordBoxScanAsync(int lineNo, string boxId)
        {
            try
            {
                DateTime dateTime = DateTime.Now;
                string time = dateTime.ToString("hh:mm:ss");
                string date = dateTime.ToString("dd/MM/yyyy");
                int version = NextVersion(lineNo);

                List<BoxLogRecord> logs = await Task.Run(() =>
                {
                    AppDatabase.AddBoxLog(lineNo, boxId, time, date);
                    return AppDatabase.GetBoxLogsByDate(lineNo, date);
                }).ConfigureAwait(true);

                if (version != CurrentVersion(lineNo))
                {
                    return;
                }

                ApplyRecent(lineNo, logs);
            }
            catch
            {
            }
        }

        private async Task LoadRecentBoxesAsync(int lineNo)
        {
            try
            {
                int version = NextVersion(lineNo);
                string date = DateTime.Now.ToString("dd/MM/yyyy");
                List<BoxLogRecord> logs = await Task.Run(() => AppDatabase.GetBoxLogsByDate(lineNo, date))
                    .ConfigureAwait(true);
                if (version != CurrentVersion(lineNo))
                {
                    return;
                }

                ApplyRecent(lineNo, logs);
            }
            catch
            {
            }
        }

        private void ApplyRecent(int lineNo, List<BoxLogRecord> logs)
        {
            var items = new List<BoxLogRecord>();
            if (logs != null)
            {
                int max = Math.Min(4, logs.Count);
                for (int i = 0; i < max; i++)
                {
                    items.Add(logs[i]);
                }
            }
            bool empty = items.Count == 0;

            if (lineNo == 1)
            {
                ic_Recent1.ItemsSource = items;
                tb_RecentEmpty1.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                ic_Recent2.ItemsSource = items;
                tb_RecentEmpty2.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private int NextVersion(int lineNo)
        {
            return lineNo == 1
                ? Interlocked.Increment(ref _recentVersion1)
                : Interlocked.Increment(ref _recentVersion2);
        }

        private int CurrentVersion(int lineNo)
        {
            return lineNo == 1
                ? Volatile.Read(ref _recentVersion1)
                : Volatile.Read(ref _recentVersion2);
        }
    }
}
