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
        private string _lastStatusText;
        private Brush _lastStatusBrush;

        public Auto_Screen()
        {
            InitializeComponent();
            Loaded += loaded;
            Unloaded += unloaded;
        }

        private void unloaded(object sender, RoutedEventArgs e)
        {
            timer.Stop();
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
                Update_Error();

                string qr1 = Common.DataQR1_ ?? string.Empty;
                string qr2 = Common.DataQR2_ ?? string.Empty;
                if (txb_Qr1.Text != qr1) txb_Qr1.Text = qr1;
                if (txb_Qr2.Text != qr2) txb_Qr2.Text = qr2;
            }
            catch
            {
            }
        }

        private void Update_Error()
        {
            DateTime dateTime = DateTime.Now;
            string formattedDate = dateTime.ToString("dd/MM/yyyy HH:mm:ss");
            if (!PLC.Isconnect)
            {
                SetErrorStatus("Mất Kết Nối PLC" + "  " + formattedDate, Brushes.Red);
            }
            else if (IPLC.List_Error > 0)
            {
                string content = AppDatabase.GetErrorContent(IPLC.List_Error).Replace("\r", "").Replace("\n", "");
                SetErrorStatus(content + "  " + formattedDate, Brushes.Red);
            }
            else
            {
                SetErrorStatus("Hệ Thống Không Lỗi", Brushes.Green);
            }
            update.bt_Blue(bt_Origin_Cum1, IPLC.S_Home_1, false);
            update.bt_Blue(bt_Origin_Cum2, IPLC.S_Home_2, false);
        }

        private void SetErrorStatus(string text, Brush brush)
        {
            if (_lastStatusText != text)
            {
                _lastStatusText = text;
                lb_Error_Status.Content = text;
            }

            if (!ReferenceEquals(_lastStatusBrush, brush))
            {
                _lastStatusBrush = brush;
                lb_Error_Status.Foreground = brush;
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

                // Ghi SQLite và đọc lại danh sách ở background để không block UI khi quét thùng.
                List<BoxLogRecord> logs = await Task.Run(() =>
                {
                    AppDatabase.AddBoxLog(lineNo, boxId, time, date);
                    return AppDatabase.GetBoxLogsByDate(lineNo, date);
                }).ConfigureAwait(true);

                if (version != CurrentVersion(lineNo))
                {
                    return; // Đã có lượt quét mới hơn, bỏ kết quả cũ.
                }

                ApplyBoxLogs(lineNo, logs);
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

                ApplyBoxLogs(lineNo, logs);
            }
            catch
            {
            }
        }

        private void ApplyBoxLogs(int lineNo, List<BoxLogRecord> logs)
        {
            var items = new List<Box>(logs.Count);
            int index = 1;
            foreach (BoxLogRecord log in logs)
            {
                items.Add(new Box
                {
                    STT = index,
                    BoxID = log.BoxID,
                    Time = log.Time,
                    Date = log.Date
                });
                index++;
            }

            if (lineNo == 1)
            {
                List_Box_C1.ItemsSource = items;
            }
            else
            {
                List_Box_C2.ItemsSource = items;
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
