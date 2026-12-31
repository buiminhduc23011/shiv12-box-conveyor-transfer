using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Text.Json;
using System.IO;
using System.IO.Ports;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Shapes;
using System.Xml.Linq;
using Conv_TF_UI.Class;
using Newtonsoft.Json;
using System.Runtime.CompilerServices;

namespace Conv_TF_UI
{
    /// <summary>
    /// Interaction logic for Setting_Screen.xaml
    /// </summary>
    public partial class Setting_Screen : UserControl
    {
        private DispatcherTimer timer;
        Update_Screen ud = new Update_Screen();
        PLC plc = PLC.Instance;
        private TextBox _kbdTarget;
        private string _kbdBuffer = string.Empty;

        public Setting_Screen()
        {
            InitializeComponent();
            InitializeKeyboard();
            Loaded += Setting_Screen_Loaded;
            Unloaded += Setting_Screen_Unloaded;
        }

        private void InitializeKeyboard()
        {
            string[] keys =
            {
                "1", "2", "3", "4", "5", "6", "7", "8", "9", "0",
                "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P",
                "A", "S", "D", "F", "G", "H", "J", "K", "L", "_",
                "Z", "X", "C", "V", "B", "N", "M", ".", "-", ":"
            };
            Style keyStyle = (Style)FindResource("KeyboardKeyButton");
            foreach (string key in keys)
            {
                var button = new Button
                {
                    Content = key,
                    Style = keyStyle,
                    Height = 38
                };
                button.Click += KbdKey_Click;
                KbdKeys.Children.Add(button);
            }
        }

        private void SettingTextBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is TextBox textBox)
            {
                e.Handled = true;
                _kbdTarget = textBox;
                _kbdBuffer = textBox.Text ?? string.Empty;
                kbd_ValueText.Text = _kbdBuffer;
                kbd_FieldTitle.Text = "NHẬP: " + FieldTitle(textBox.Name);
                kbd_Overlay.Visibility = Visibility.Visible;
            }
        }

        private static string FieldTitle(string name)
        {
            switch (name)
            {
                case "txb_Port_1": return "COM QR1 - CỤM 1";
                case "txb_Name_UR1": return "UR ID - CỤM 1";
                case "txb_Ip_Robot_1": return "ROBOT IP - CỤM 1";
                case "txb_Port_Robot_1": return "ROBOT PORT - CỤM 1";
                case "txb_Port_2": return "COM QR2 - CỤM 2";
                case "txb_Name_UR2": return "UR ID - CỤM 2";
                case "txb_Ip_Robot_2": return "ROBOT IP - CỤM 2";
                case "txb_Port_Robot_2": return "ROBOT PORT - CỤM 2";
                case "txb_IP_PLC": return "IP PLC";
                case "txb_Port_PLC": return "PORT PLC";
                case "txb_IP_Server": return "IP SERVER";
                case "txb_Port_Server": return "PORT SERVER";
                default: return name;
            }
        }

        private void KbdKey_Click(object sender, RoutedEventArgs e)
        {
            if (_kbdTarget == null || !(sender is Button button) || !(button.Content is string key))
            {
                return;
            }
            if (_kbdBuffer.Length < 64)
            {
                _kbdBuffer += key;
                kbd_ValueText.Text = _kbdBuffer;
            }
        }

        private void KbdClear_Click(object sender, RoutedEventArgs e)
        {
            if (_kbdTarget == null)
            {
                return;
            }
            _kbdBuffer = string.Empty;
            kbd_ValueText.Text = _kbdBuffer;
        }

        private void KbdBackspace_Click(object sender, RoutedEventArgs e)
        {
            if (_kbdTarget == null || _kbdBuffer.Length == 0)
            {
                return;
            }
            _kbdBuffer = _kbdBuffer.Substring(0, _kbdBuffer.Length - 1);
            kbd_ValueText.Text = _kbdBuffer;
        }

        private void KbdCancel_Click(object sender, RoutedEventArgs e)
        {
            CloseKeyboard();
        }

        private void KbdOk_Click(object sender, RoutedEventArgs e)
        {
            if (_kbdTarget != null)
            {
                _kbdTarget.Text = _kbdBuffer;
            }
            CloseKeyboard();
        }

        private void Kbd_Backdrop_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Chỉ chặn click xuyên xuống form khi chạm đúng vùng nền tối, không chặn phím bên trong bàn phím.
            if (ReferenceEquals(e.OriginalSource, kbd_Overlay))
            {
                e.Handled = true;
            }
        }

        private void CloseKeyboard()
        {
            kbd_Overlay.Visibility = Visibility.Collapsed;
            _kbdTarget = null;
            _kbdBuffer = string.Empty;
        }

        private void Setting_Screen_Unloaded(object sender, RoutedEventArgs e)
        {
            timer.Stop();
        }

        private void Setting_Screen_Loaded(object sender, RoutedEventArgs e)
        {
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(200);
            timer.Tick += Timer_Tick;
            timer.Start();
            //
            PopulateComPorts(cb_Port_1, Common.Port_QR_1);
            txb_Ip_Robot_1.Text = Common.IP_Robot_1;
            txb_Port_Robot_1.Text = Common.Port_Robot_1.ToString();
            //
            PopulateComPorts(cb_Port_2, Common.Port_QR_2);
            txb_Ip_Robot_2.Text = Common.IP_Robot_2;
            txb_Port_Robot_2.Text = Common.Port_Robot_2.ToString();
            //
            txb_IP_PLC.Text = Common.IP_PLC;
            txb_Port_PLC.Text = Common.Port_PLC.ToString();
            //
            txb_IP_Server.Text = Common.IP_Server;
            txb_Port_Server.Text = Common.Port_Server.ToString();
            //
            txb_Name_UR1.Text = Common.ID_Robot_1;
            txb_Name_UR2.Text = Common.ID_Robot_2;
        }

        private void PopulateComPorts(ComboBox combo, string current)
        {
            var ports = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] available = SerialPort.GetPortNames();
            if (available != null)
            {
                foreach (string port in available)
                {
                    if (!string.IsNullOrWhiteSpace(port))
                    {
                        ports.Add(port.Trim());
                    }
                }
            }

            if (ports.Count == 0)
            {
                for (int i = 1; i <= 16; i++)
                {
                    ports.Add("COM" + i);
                }
            }

            string selected = (current ?? string.Empty).Trim();
            if (selected.Length > 0)
            {
                ports.Add(selected);
            }

            var list = new List<string>(ports);
            list.Sort(CompareComPorts);
            combo.ItemsSource = list;
            string match = list.FirstOrDefault(p => string.Equals(p, selected, StringComparison.OrdinalIgnoreCase));
            combo.SelectedItem = match;
        }

        private static int CompareComPorts(string a, string b)
        {
            int na = ParseComNumber(a);
            int nb = ParseComNumber(b);
            if (na >= 0 && nb >= 0)
            {
                return na.CompareTo(nb);
            }
            if (na >= 0)
            {
                return -1;
            }
            if (nb >= 0)
            {
                return 1;
            }
            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static int ParseComNumber(string value)
        {
            if (!string.IsNullOrEmpty(value) && value.StartsWith("COM", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(value.Substring(3), out int number))
            {
                return number;
            }
            return -1;
        }

        private static string GetComPortValue(ComboBox combo)
        {
            string value = combo.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(value))
            {
                value = combo.Text;
            }
            return (value ?? string.Empty).Trim();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (!IsLoaded || !IsVisible)
            {
                return;
            }

            try
            {
                Update_Screen();
            }
            catch
            {
            }
        }

        void Update_Screen()
        {
            ud.bt_Isconnect(S_PLC, PLC.Isconnect);
            ud.bt_Isconnect(S_Server, MainWindow.ConnectSocket);
            ud.bt_Isconnect(S_QR1, MainWindow.isSerialPort1Initialized);
            ud.bt_Isconnect(S_QR2, MainWindow.isSerialPort2Initialized);
            ud.bt_Isconnect(S_UR1, MainWindow.Ur1_Connected);
            ud.bt_Isconnect(S_UR2, MainWindow.Ur2_Connected);
            ud.bt_Blue(Off_Coi, IPLC.OFF_Buzzer, false);
        }

        private void bt_Save_Click(object sender, RoutedEventArgs e)
        {
            string portQr1 = GetComPortValue(cb_Port_1);
            string portQr2 = GetComPortValue(cb_Port_2);
            var settings = new Dictionary<string, string>
            {
                ["Port_QR_1"] = portQr1,
                ["IP_Robot_1"] = txb_Ip_Robot_1.Text,
                ["Port_Port_1"] = txb_Port_Robot_1.Text,
                ["IDUR1"] = txb_Name_UR1.Text,
                //
                ["Port_QR_2"] = portQr2,
                ["IP_Robot_2"] = txb_Ip_Robot_2.Text,
                ["Port_Port_2"] = txb_Port_Robot_2.Text,
                ["IDUR2"] = txb_Name_UR2.Text,
                //
                ["IP_PLC"] = txb_IP_PLC.Text,
                ["Port_PLC"] = txb_Port_PLC.Text,
                //
                ["IP_Server"] = txb_IP_Server.Text,
                ["Port_Server"] = txb_Port_Server.Text,
            };
            AppDatabase.SaveSettings(settings);

            // Áp dụng ngay cấu hình mới cho vòng poll PLC trực tiếp và các luồng khác.
            Common.Port_QR_1 = portQr1;
            Common.IP_Robot_1 = txb_Ip_Robot_1.Text;
            if (int.TryParse(txb_Port_Robot_1.Text, out int robot1Port)) Common.Port_Robot_1 = robot1Port;
            Common.ID_Robot_1 = txb_Name_UR1.Text;
            Common.Port_QR_2 = portQr2;
            Common.IP_Robot_2 = txb_Ip_Robot_2.Text;
            if (int.TryParse(txb_Port_Robot_2.Text, out int robot2Port)) Common.Port_Robot_2 = robot2Port;
            Common.ID_Robot_2 = txb_Name_UR2.Text;
            Common.IP_PLC = txb_IP_PLC.Text;
            if (int.TryParse(txb_Port_PLC.Text, out int plcPort)) Common.Port_PLC = plcPort;
            Common.IP_Server = txb_IP_Server.Text;
            if (int.TryParse(txb_Port_Server.Text, out int serverPort)) Common.Port_Server = serverPort;

            MessageBox.Show("Đã Lưu Hoàn Thành");
        }

        private void bt_Off_Buzzer(object sender, RoutedEventArgs e)
        {
            var data = new Dictionary<string, object>
                        {
                            { "OFF_Buzzer", !IPLC.OFF_Buzzer }
                        };
            string jsonData = JsonConvert.SerializeObject(data);
            plc.Write(jsonData);
        }
    }
}
