using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Conv_TF_UI.Class;
using Newtonsoft.Json;

namespace Conv_TF_UI
{
    /// <summary>
    /// Interaction logic for Auto_Screen.xaml
    /// </summary>
    /// 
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
        Update_Screen update = new Update_Screen();
        private DispatcherTimer timer;
        PLC plc = new PLC();

        private int _boxLogVersion1;
        private int _boxLogVersion2;

        // Bảng màu dịu, freeze sẵn để tick 200ms không cấp phát lại.
        private static readonly Brush WhiteBrush = Freeze(255, 255, 255);
        private static readonly Brush ChipOkBrush = Freeze(111, 168, 138);
        private static readonly Brush ChipBadBrush = Freeze(196, 131, 131);
        private static readonly Brush ChipManualBrush = Freeze(206, 156, 87);
        private static readonly Brush ChipIdleBrush = Freeze(156, 168, 180);
        private static readonly Brush BoxPresentBrush = Freeze(214, 160, 92);
        private static readonly Brush BoxEmptyFillBrush = Freeze(241, 245, 249);
        private static readonly Brush BoxEmptyStrokeBrush = Freeze(203, 213, 225);
        private static readonly DoubleCollection DashedStroke = CreateDash();

        private static Brush Freeze(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static DoubleCollection CreateDash()
        {
            var dash = new DoubleCollection { 4, 3 };
            dash.Freeze();
            return dash;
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

        private static void SetFill(Shape shape, Brush brush)
        {
            if (!ReferenceEquals(shape.Fill, brush))
            {
                shape.Fill = brush;
            }
        }

        private static void SetStroke(Shape shape, Brush brush)
        {
            if (!ReferenceEquals(shape.Stroke, brush))
            {
                shape.Stroke = brush;
            }
        }

        private static void SetBadge(Border border, TextBlock textBlock, string text, Brush background)
        {
            SetBackground(border, background);
            SetText(textBlock, text, WhiteBrush);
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

            string today = DateTime.Now.ToString("dd/MM/yyyy");
            _ = LoadBoxLogsAsync(1, today);
            _ = LoadBoxLogsAsync(2, today);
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
                update.bt_Blue(bt_Origin_Cum1, IPLC.S_Home_1, false);
                update.bt_Blue(bt_Origin_Cum2, IPLC.S_Home_2, false);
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
            int sensorIndex = isLine1 ? 21 : 39; // X25 / X47
            bool hasBox = plcOn && sensorIndex < IPLC.X.Length && IPLC.X[sensorIndex];

            // Trạng thái thùng
            Brush boxFill = hasBox ? BoxPresentBrush : BoxEmptyFillBrush;
            Brush boxStroke = hasBox ? BoxPresentBrush : BoxEmptyStrokeBrush;
            DoubleCollection dash = hasBox ? null : DashedStroke;
            string boxText = hasBox ? "CÓ THÙNG" : "KHÔNG CÓ THÙNG";

            if (isLine1)
            {
                SetFill(rect_Box1, boxFill);
                SetStroke(rect_Box1, boxStroke);
                if (!ReferenceEquals(rect_Box1.StrokeDashArray, dash)) rect_Box1.StrokeDashArray = dash;
                SetText(tb_Box1, boxText, hasBox ? WhiteBrush : ChipIdleBrush);

                SetBadge(bd_UrConn1, tb_UrConn1, urOn ? "OK" : "MẤT KN", urOn ? ChipOkBrush : ChipBadBrush);
                SetBadge(bd_Allow1, tb_Allow1, !plcOn ? "--" : allow ? "CÓ" : "KHÔNG", !plcOn ? ChipIdleBrush : allow ? ChipOkBrush : ChipManualBrush);
                SetBadge(bd_Req1, tb_Req1, !plcOn ? "--" : ControlText(control), !plcOn ? ChipIdleBrush : control == 0 ? ChipIdleBrush : ChipManualBrush);
                SetBadge(bd_Home1, tb_Home1, !plcOn ? "--" : home ? "ĐÃ VỀ GỐC" : homeReq ? "ĐANG VỀ GỐC" : "CHƯA VỀ GỐC",
                    !plcOn ? ChipIdleBrush : home ? ChipOkBrush : homeReq ? ChipManualBrush : ChipBadBrush);
            }
            else
            {
                SetFill(rect_Box2, boxFill);
                SetStroke(rect_Box2, boxStroke);
                if (!ReferenceEquals(rect_Box2.StrokeDashArray, dash)) rect_Box2.StrokeDashArray = dash;
                SetText(tb_Box2, boxText, hasBox ? WhiteBrush : ChipIdleBrush);

                SetBadge(bd_UrConn2, tb_UrConn2, urOn ? "OK" : "MẤT KN", urOn ? ChipOkBrush : ChipBadBrush);
                SetBadge(bd_Allow2, tb_Allow2, !plcOn ? "--" : allow ? "CÓ" : "KHÔNG", !plcOn ? ChipIdleBrush : allow ? ChipOkBrush : ChipManualBrush);
                SetBadge(bd_Req2, tb_Req2, !plcOn ? "--" : ControlText(control), !plcOn ? ChipIdleBrush : control == 0 ? ChipIdleBrush : ChipManualBrush);
                SetBadge(bd_Home2, tb_Home2, !plcOn ? "--" : home ? "ĐÃ VỀ GỐC" : homeReq ? "ĐANG VỀ GỐC" : "CHƯA VỀ GỐC",
                    !plcOn ? ChipIdleBrush : home ? ChipOkBrush : homeReq ? ChipManualBrush : ChipBadBrush);
            }
        }

        private static string ControlText(int value)
        {
            switch (value)
            {
                case 0: return "KHÔNG";
                case 1: return "THAY TẤM";
                case 2: return "THAY KHAY";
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

                UpdateBoxCount(lineNo, logs.Count);
            }
            catch
            {
            }
        }

        private async Task LoadBoxLogsAsync(int lineNo, string date)
        {
            try
            {
                int version = NextVersion(lineNo);
                List<BoxLogRecord> logs = await Task.Run(() => AppDatabase.GetBoxLogsByDate(lineNo, date))
                    .ConfigureAwait(true);
                if (version != CurrentVersion(lineNo))
                {
                    return;
                }

                UpdateBoxCount(lineNo, logs.Count);
            }
            catch
            {
            }
        }

        private void UpdateBoxCount(int lineNo, int count)
        {
            string text = count + " thùng";
            if (lineNo == 1)
            {
                if (tb_Count1.Text != text) tb_Count1.Text = text;
            }
            else
            {
                if (tb_Count2.Text != text) tb_Count2.Text = text;
            }
        }

        private int NextVersion(int lineNo)
        {
            return lineNo == 1
                ? Interlocked.Increment(ref _boxLogVersion1)
                : Interlocked.Increment(ref _boxLogVersion2);
        }

        private int CurrentVersion(int lineNo)
        {
            return lineNo == 1
                ? Volatile.Read(ref _boxLogVersion1)
                : Volatile.Read(ref _boxLogVersion2);
        }
    }
}
