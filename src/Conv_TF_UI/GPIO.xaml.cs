using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Conv_TF_UI
{
    public sealed class IoRow : INotifyPropertyChanged
    {
        private static readonly Brush OnBackground = Freeze(84, 118, 98);
        private static readonly Brush OnForeground = Freeze(255, 255, 255);
        private static readonly Brush OffBackground = Freeze(226, 232, 240);
        private static readonly Brush OffForeground = Freeze(100, 116, 139);

        private bool _isOn;

        public IoRow(string address, string description)
        {
            Address = address;
            Description = description;
        }

        public string Address { get; }
        public string Description { get; }

        public bool IsOn
        {
            get => _isOn;
            set
            {
                if (_isOn == value)
                {
                    return;
                }
                _isOn = value;
                OnPropertyChanged(nameof(IsOn));
                OnPropertyChanged(nameof(StateText));
                OnPropertyChanged(nameof(StateBrush));
                OnPropertyChanged(nameof(StateForeground));
            }
        }

        public string StateText => _isOn ? "BẬT" : "TẮT";
        public Brush StateBrush => _isOn ? OnBackground : OffBackground;
        public Brush StateForeground => _isOn ? OnForeground : OffForeground;

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private static Brush Freeze(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }
    }

    public partial class GPIO : UserControl
    {
        private DispatcherTimer timer;
        private readonly List<IoRow> _x1 = new List<IoRow>();
        private readonly List<IoRow> _x2 = new List<IoRow>();
        private readonly List<IoRow> _x3 = new List<IoRow>();
        private readonly List<IoRow> _y1 = new List<IoRow>();
        private readonly List<IoRow> _y2 = new List<IoRow>();
        private readonly List<IoRow> _y3 = new List<IoRow>();
        private readonly Button[] _tabs;
        private Button _activeTab;

        private static readonly Brush TabActiveBrush = Freeze(96, 124, 150);
        private static readonly Brush TabActiveBorderBrush = Freeze(76, 104, 128);
        private static readonly Brush TabActiveForeground = Freeze(255, 255, 255);
        private static readonly Brush TabInactiveBrush = Freeze(255, 255, 255);
        private static readonly Brush TabInactiveBorderBrush = Freeze(166, 176, 186);
        private static readonly Brush TabInactiveForeground = Freeze(51, 65, 85);

        private static readonly string[] InputAddresses =
        {
            "X0", "X1", "X2", "X3", "X4", "X5", "X6", "X7",
            "X10", "X11", "X12", "X13", "X14", "X15", "X16", "X17",
            "X20", "X21", "X22", "X23", "X24", "X25", "X26", "X27",
            "X30", "X31", "X32", "X33", "X34", "X35", "X36", "X37",
            "X40", "X41", "X42", "X43", "X44", "X45", "X46", "X47",
            "X50", "X51", "X52", "X53", "X54", "X55", "X56", "X57",
            "X60", "X61", "X62", "X63", "X64", "X65", "X66", "X67",
            "X70", "X71", "X72", "X73", "X74", "X75", "X76"
        };

        private static readonly string[] InputDescriptions =
        {
            "Nút dừng khẩn 1",
            "Nút gạt Auto/Man",
            "Nút nhấn Start",
            "Nút nhấn Stop",
            "Cảm biến an toàn 1",
            "Cảm biến kẹp thùng 1 (Tiến)",
            "Cảm biến kẹp thùng 1 (Lùi)",
            "Cảm biến dừng băng tải belt 1",
            "Robot báo đầy thùng cụm 1",
            "Robot yêu cầu thêm tấm cụm 1",
            "Cảm biến nâng tấm 1 (Tiến)",
            "Cảm biến hạ tấm 1 (Lùi)",
            "Cảm biến vị trí gốc cụm tay xoay 1",
            "Cảm biến nâng cụm tay xoay 1 (Lùi)",
            "Cảm biến hạ cụm tay xoay 1 (Tiến)",
            "Cảm biến hạ thùng 1 (Tiến)",
            "Cảm biến nâng thùng 1 (Lùi)",
            "Cảm biến kẹp thùng cụm cấp 1 (Tiến)",
            "Cảm biến kẹp thùng cụm cấp 1 (Lùi)",
            "Cảm biến hạ kẹp thùng cụm cấp 1 (Tiến)",
            "Cảm biến nâng kẹp thùng cụm cấp 1 (Lùi)",
            "Cảm biến check thùng 1",
            "Cảm biến an toàn 2",
            "Cảm biến kẹp thùng 2 (Tiến)",
            "Cảm biến kẹp thùng 2 (Lùi)",
            "Cảm biến dừng băng tải belt 2",
            "Robot yêu cầu thêm tấm cụm 2",
            "Robot báo đầy thùng cụm 2",
            "Cảm biến nâng tấm 2 (Tiến)",
            "Cảm biến hạ tấm 2 (Lùi)",
            "Cảm biến vị trí gốc cụm tay xoay 2",
            "Cảm biến nâng cụm tay xoay 2 (Lùi)",
            "Cảm biến hạ cụm tay xoay 2 (Tiến)",
            "Cảm biến hạ thùng 2 (Tiến)",
            "Cảm biến nâng thùng 2 (Lùi)",
            "Cảm biến kẹp thùng cụm cấp 2 (Tiến)",
            "Cảm biến kẹp thùng cụm cấp 2 (Lùi)",
            "Cảm biến hạ kẹp thùng cụm cấp 2 (Tiến)",
            "Cảm biến nâng kẹp thùng cụm cấp 2 (Lùi)",
            "Cảm biến check thùng 2",
            "Cảm biến Stopper 1 Up",
            "Cảm biến Stopper 1 Down",
            "Cảm biến Stopper 2 Up",
            "Cảm biến Stopper 2 Down",
            "Cảm biến dừng băng tải Roller 1",
            "Cảm biến check băng tải RGV",
            "Công tắc hành trình cụm 1",
            "Công tắc hành trình cụm 2",
            "Cảm biến 1 cuối băng tải finish",
            "Nút Start trên hộp nút nhấn 1",
            "Nút Start trên hộp nút nhấn 2",
            "Cảm biến vị trí lấy tấm cụm 1",
            "Cảm biến vị trí lấy tấm cụm 2",
            "Cảm biến check hút 1",
            "Cảm biến check hút 2",
            "Nút Stop trên hộp nút nhấn 1",
            "Nút Stop trên hộp nút nhấn 2",
            "Nút EMG trên hộp nút nhấn 1",
            "Nút EMG trên hộp nút nhấn 2",
            "Cảm biến 2 băng tải finish",
            "Dự phòng",
            "Dự phòng",
            "Dự phòng"
        };

        private static readonly string[] OutputAddresses =
        {
            "Y0", "Y1", "Y2", "Y3", "Y4", "Y5", "Y6", "Y7",
            "Y10", "Y11", "Y12", "Y13", "Y14", "Y15", "Y16", "Y17",
            "Y20", "Y21", "Y22", "Y23", "Y24", "Y25", "Y26", "Y27",
            "Y30", "Y31", "Y32", "Y33", "Y34", "Y35", "Y36", "Y37",
            "Y40", "Y41", "Y42", "Y43", "Y44", "Y45", "Y46", "Y47",
            "Y50", "Y51", "Y52", "Y53", "Y54", "Y55", "Y56", "Y57",
            "Y60", "Y61", "Y62", "Y63", "Y64", "Y65", "Y66", "Y67",
            "Y70", "Y71", "Y72", "Y73", "Y74", "Y75", "Y76"
        };

        private static readonly string[] OutputDescriptions =
        {
            "Xy lanh xoay đến vị trí thả tấm 1",
            "Xy lanh xoay đến vị trí thả tấm 2",
            "Băng tải belt 1 chạy thuận",
            "Băng tải belt 1 chạy nghịch",
            "Xy lanh xoay đến vị trí gốc 1",
            "Xy lanh xoay đến vị trí gốc 2",
            "Đèn nút nhấn Start",
            "Đèn nút nhấn Stop",
            "Dự phòng",
            "Dự phòng",
            "Đèn đỏ đèn tháp",
            "Đèn vàng đèn tháp",
            "Đèn xanh đèn tháp",
            "Buzzer",
            "Băng tải belt 2 chạy thuận",
            "Băng tải belt 2 chạy nghịch",
            "Băng tải roller lấy thùng cụm 1",
            "Băng tải chuyển thùng RGV lùi",
            "Băng tải chuyển thùng RGV tiến",
            "Băng tải roller lấy thùng cụm 2",
            "Băng tải belt finish",
            "Van kẹp thùng cụm 1",
            "Van nhả kẹp thùng cụm 1",
            "Stopper 0 Up",
            "Stopper 0 Down",
            "Van hút tấm 1",
            "Van hạ tấm cụm 1",
            "Van nâng tấm cụm 1",
            "Van hạ cụm 1",
            "Van nâng cụm 1",
            "Van hạ thùng 1 xuống",
            "Van nâng thùng 1 lên",
            "Van kẹp thùng cụm cấp 1",
            "Van nhả kẹp thùng cụm cấp 1",
            "Van hạ kẹp thùng cụm cấp 1",
            "Van nâng kẹp thùng cụm cấp 1",
            "Van kẹp thùng cụm 2",
            "Van nhả thùng cụm 2",
            "Dự phòng",
            "Dự phòng",
            "Van hút tấm 2",
            "Van hạ tấm cụm 2",
            "Van nâng tấm cụm 2",
            "Van hạ cụm 2",
            "Van nâng cụm 2",
            "Van hạ thùng 2 xuống",
            "Van nâng thùng 2 lên",
            "Van kẹp thùng cụm cấp 2",
            "Van nhả kẹp thùng cụm cấp 2",
            "Van hạ kẹp thùng cụm cấp 2",
            "Van nâng kẹp thùng cụm cấp 2",
            "Van Stopper 1 Up",
            "Van Stopper 1 Down",
            "Van Stopper 2 Up",
            "Van Stopper 2 Down",
            "Đã thêm khay 1",
            "Đã thêm tấm 2",
            "Đã thêm tấm 1",
            "Đã thêm khay 2",
            "Dự phòng",
            "Đèn đỏ đèn tháp 1",
            "Đèn vàng đèn tháp 1",
            "Buzzer 1"
        };

        public GPIO()
        {
            InitializeComponent();
            _tabs = new[] { bt_TabX1, bt_TabX2, bt_TabX3, bt_TabY1, bt_TabY2, bt_TabY3 };
            BuildRows();
            SelectTab(bt_TabX1, 0);
            Loaded += loaded;
            Unloaded += unloaded;
        }

        private void BuildRows()
        {
            AddSlice(_x1, InputAddresses, InputDescriptions, 0, 21);
            AddSlice(_x2, InputAddresses, InputDescriptions, 21, 21);
            AddSlice(_x3, InputAddresses, InputDescriptions, 42, 21);
            AddSlice(_y1, OutputAddresses, OutputDescriptions, 0, 21);
            AddSlice(_y2, OutputAddresses, OutputDescriptions, 21, 21);
            AddSlice(_y3, OutputAddresses, OutputDescriptions, 42, 21);
        }

        private static void AddSlice(List<IoRow> rows, string[] addresses, string[] descriptions, int start, int count)
        {
            int max = Math.Min(addresses.Length, descriptions.Length);
            int end = Math.Min(max, start + count);
            for (int i = start; i < end; i++)
            {
                rows.Add(new IoRow(addresses[i], descriptions[i]));
            }
        }

        private void Tab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && int.TryParse(button.Tag?.ToString(), out int index))
            {
                SelectTab(button, index);
            }
        }

        private void SelectTab(Button activeTab, int index)
        {
            _activeTab = activeTab;
            foreach (Button tab in _tabs)
            {
                bool active = ReferenceEquals(tab, activeTab);
                tab.Background = active ? TabActiveBrush : TabInactiveBrush;
                tab.Foreground = active ? TabActiveForeground : TabInactiveForeground;
                tab.BorderBrush = active ? TabActiveBorderBrush : TabInactiveBorderBrush;
            }

            ListIo.ItemsSource = index == 0 ? _x1 : index == 1 ? _x2 : index == 2 ? _x3 : index == 3 ? _y1 : index == 4 ? _y2 : _y3;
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
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (!IsLoaded || !IsVisible)
            {
                return;
            }

            // DispatcherTimer đã chạy trên UI thread: cập nhật trực tiếp, không Sleep để tránh treo UI.
            try
            {
                Update_Error();
            }
            catch
            {
            }
        }

        private void Update_Error()
        {
            UpdateSlice(_x1, IPLC.X, 0);
            UpdateSlice(_x2, IPLC.X, 21);
            UpdateSlice(_x3, IPLC.X, 42);
            UpdateSlice(_y1, IPLC.Y, 0);
            UpdateSlice(_y2, IPLC.Y, 21);
            UpdateSlice(_y3, IPLC.Y, 42);
        }

        private static void UpdateSlice(List<IoRow> rows, bool[] values, int offset)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                int plcIndex = offset + i;
                rows[i].IsOn = values != null && plcIndex < values.Length && values[plcIndex];
            }
        }

        private static Brush Freeze(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }
    }
}
