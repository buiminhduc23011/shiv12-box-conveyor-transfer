using Conv_TF_UI.Class;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Conv_TF_UI
{
    /// <summary>
    /// Interaction logic for History_Log_Screen.xaml
    /// </summary>
    /// 
    public class Items_Error_ReFill
    {
        public string Content_ { get; set; }
        public string Time { get; set; }
    }
    public partial class History_Log_Screen : UserControl
    {
        private DispatcherTimer timer;
        public History_Log_Screen()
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
            timer.Interval = TimeSpan.FromMilliseconds(500);
            timer.Tick += Timer_Tick;
            timer.Start();
            LoadItems();
        }
        private void Timer_Tick(object sender, EventArgs e)
        {
            if (IPLC.List_Error > 0)
            {
                LoadItems();
            }

        }
        private void LoadItems()
        {
            try
            {
                List<ErrorHistoryRecord> history = AppDatabase.GetErrorHistory(1000);
                var items = new List<Items_Error>();
                int index = 1;
                foreach (ErrorHistoryRecord record in history)
                {
                    items.Add(new Items_Error
                    {
                        STT = index,
                        Content_ = record.Content_,
                        Time = record.Time
                    });
                    index++;
                }
                List_Error.ItemsSource = items;
            }
            catch
            {
            }
        }
    }
}
