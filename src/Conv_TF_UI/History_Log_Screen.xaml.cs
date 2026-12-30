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
    public class Items_Error_ReFill
    {
        public string Content_ { get; set; }
        public string Time { get; set; }
    }
    public partial class History_Log_Screen : UserControl
    {
        private const int PageSize = 8;
        private const int MaxRecords = 5000;
        private readonly List<Items_Error> _allItems = new List<Items_Error>();
        private int _pageIndex;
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
                List<ErrorHistoryRecord> history = await Task.Run(() => AppDatabase.GetErrorHistory(MaxRecords))
                    .ConfigureAwait(true);
                if (version != Volatile.Read(ref _loadVersion))
                {
                    return;
                }

                _allItems.Clear();
                int index = 1;
                foreach (ErrorHistoryRecord record in history)
                {
                    _allItems.Add(new Items_Error
                    {
                        STT = index,
                        Content_ = NormalizeContent(record.Content_),
                        Time = record.Time
                    });
                    index++;
                }

                ShowPage();
            }
            catch
            {
            }
        }

        private static string NormalizeContent(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return "(Không có nội dung)";
            }

            string text = content.Replace("\r", " ").Replace("\n", " ").Trim();
            while (text.Contains("  "))
            {
                text = text.Replace("  ", " ");
            }

            if (string.Equals(text, "Mất Kết Nối PLC", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "Mất kết nối PLC", StringComparison.OrdinalIgnoreCase))
            {
                return "Mất kết nối PLC";
            }

            return text;
        }

        private void ShowPage()
        {
            int totalItems = _allItems.Count;
            int totalPages = Math.Max(1, (totalItems + PageSize - 1) / PageSize);
            if (_pageIndex >= totalPages)
            {
                _pageIndex = totalPages - 1;
            }
            if (_pageIndex < 0)
            {
                _pageIndex = 0;
            }

            var pageItems = new List<Items_Error>(PageSize);
            int start = _pageIndex * PageSize;
            int end = Math.Min(start + PageSize, totalItems);
            for (int i = start; i < end; i++)
            {
                pageItems.Add(_allItems[i]);
            }

            List_Error.ItemsSource = pageItems;
            tb_Empty.Visibility = totalItems == 0 ? Visibility.Visible : Visibility.Collapsed;
            tb_PageInfo.Text = "Trang " + (_pageIndex + 1) + " / " + totalPages + "  ·  " + totalItems + " bản ghi";
            bt_PrevPage.IsEnabled = _pageIndex > 0;
            bt_NextPage.IsEnabled = _pageIndex < totalPages - 1;
        }

        private void PrevPage_Click(object sender, RoutedEventArgs e)
        {
            if (_pageIndex > 0)
            {
                _pageIndex--;
                ShowPage();
            }
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            int totalPages = Math.Max(1, (_allItems.Count + PageSize - 1) / PageSize);
            if (_pageIndex < totalPages - 1)
            {
                _pageIndex++;
                ShowPage();
            }
        }
    }
}
