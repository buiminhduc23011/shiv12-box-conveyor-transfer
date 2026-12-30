using Conv_TF_UI.Class;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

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
        private int _loadVersion;
        private bool _subscribed;

        public History_Log_Screen()
        {
            InitializeComponent();
            Loaded += loaded;
            Unloaded += unloaded;
        }

        private void unloaded(object sender, RoutedEventArgs e)
        {
            if (_subscribed)
            {
                AppDatabase.ErrorHistoryChanged -= OnErrorHistoryChanged;
                _subscribed = false;
            }

            // Vô hiệu hóa kết quả của lượt đọc đang chạy (nếu có).
            Interlocked.Increment(ref _loadVersion);
        }

        private void loaded(object sender, RoutedEventArgs e)
        {
            if (!_subscribed)
            {
                AppDatabase.ErrorHistoryChanged += OnErrorHistoryChanged;
                _subscribed = true;
            }

            _ = LoadItemsAsync();
        }

        private void OnErrorHistoryChanged()
        {
            // Sự kiện có thể phát từ thread nền (vòng ghi log lỗi), chuyển về UI thread.
            if (Dispatcher.HasShutdownStarted)
            {
                return;
            }

            Dispatcher.BeginInvoke(new Action(() => _ = LoadItemsAsync()));
        }

        private async Task LoadItemsAsync()
        {
            int version = Interlocked.Increment(ref _loadVersion);
            try
            {
                List<ErrorHistoryRecord> history = await Task.Run(() => AppDatabase.GetErrorHistory(1000))
                    .ConfigureAwait(true);
                if (version != Volatile.Read(ref _loadVersion))
                {
                    return;
                }

                var items = new List<Items_Error>(history.Count);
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
