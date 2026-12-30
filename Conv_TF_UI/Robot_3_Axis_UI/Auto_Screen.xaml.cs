using System;
using System.Collections.Generic;
using System.Threading;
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
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            try
            {
                Dispatcher.Invoke(() =>
                {
                    Update_Error();
                    txb_Qr1.Text = Common.DataQR1_;
                    txb_Qr2.Text = Common.DataQR2_;
                });
                Thread.Sleep(200);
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
                lb_Error_Status.Content = "Mất Kết Nối PLC" + "  " + formattedDate;
                lb_Error_Status.Foreground = Brushes.Red;
            }
            else if (IPLC.List_Error > 0)
            {
                string content = AppDatabase.GetErrorContent(IPLC.List_Error).Replace("\r", "").Replace("\n", "");
                lb_Error_Status.Content = content + "  " + formattedDate;
                lb_Error_Status.Foreground = Brushes.Red;
            }
            else
            {
                lb_Error_Status.Content = "Hệ Thống Không Lỗi";
                lb_Error_Status.Foreground = Brushes.Green;
            }
            update.bt_Blue(bt_Origin_Cum1, IPLC.S_Home_1, false);
            update.bt_Blue(bt_Origin_Cum2, IPLC.S_Home_2, false);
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
            try
            {
                DateTime dateTime = DateTime.Now;
                string time = dateTime.ToString("hh:mm:ss");
                string date = dateTime.ToString("dd/MM/yyyy");
                AppDatabase.AddBoxLog(lineNo, boxId, time, date);
                RefreshBoxLogs(lineNo, date);
            }
            catch
            {
            }
        }

        private void RefreshBoxLogs(int lineNo, string date)
        {
            List<BoxLogRecord> logs = AppDatabase.GetBoxLogsByDate(lineNo, date);
            var items = new List<Box>();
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
    }
}
