using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DBI.Drivers.Modbus.TCP;
using Conv_TF_UI.Class;
using System.IO.Ports;
using SocketIOClient;
using System.Linq.Expressions;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.Windows.Controls;
using System.Windows.Input;
using System.IO;
using System.Windows.Media.Media3D;


namespace Conv_TF_UI
{
    public partial class MainWindow : Window
    {
        //Screen - tạo lazy khi mở lần đầu, chỉ màn đang hiển thị mới chạy timer.
        private Home_Screen _homeScreen;
        private Auto_Screen _autoScreen;
        private Manual_Screen _manualScreen;
        private History_Log_Screen _historyScreen;
        private Setting_Screen _settingScreen;
        private GPIO _gpioScreen;
        private UserControl _currentScreen;

        // Bảng màu công nghiệp xanh thép tối vừa + nhấn xanh dương.
        private static readonly Brush NavActiveBrush = CreateNavBrush(75, 154, 214);
        private static readonly Brush NavInactiveBrush = CreateNavBrush(42, 61, 82);
        private static readonly Brush NavActiveBorderBrush = CreateNavBrush(51, 119, 173);
        private static readonly Brush NavInactiveBorderBrush = CreateNavBrush(70, 94, 120);
        private static readonly Brush NavActiveForeground = CreateNavBrush(255, 255, 255);
        private static readonly Brush NavInactiveForeground = CreateNavBrush(207, 218, 229);
        private static readonly Brush HdrOkChipBg = CreateNavBrush(31, 58, 46);
        private static readonly Brush HdrOkChipFg = CreateNavBrush(76, 195, 138);
        private static readonly Brush HdrOkChipBorder = CreateNavBrush(62, 122, 93);
        private static readonly Brush HdrBadChipBg = CreateNavBrush(67, 38, 42);
        private static readonly Brush HdrBadChipFg = CreateNavBrush(240, 122, 114);
        private static readonly Brush HdrBadChipBorder = CreateNavBrush(122, 66, 66);
        private static readonly Brush HdrManualChipBg = CreateNavBrush(62, 51, 32);
        private static readonly Brush HdrManualChipFg = CreateNavBrush(232, 185, 92);
        private static readonly Brush HdrManualChipBorder = CreateNavBrush(122, 100, 58);
        private static readonly Brush HdrErrorBgBrush = CreateNavBrush(67, 38, 42);
        private static readonly Brush HdrOkBgBrush = CreateNavBrush(31, 58, 46);
        private static readonly Brush HdrErrorBorderBrush = CreateNavBrush(122, 66, 66);
        private static readonly Brush HdrOkBorderBrush = CreateNavBrush(58, 112, 85);
        private static readonly Brush HdrTextRedBrush = CreateNavBrush(240, 122, 114);
        private static readonly Brush HdrTextGreenBrush = CreateNavBrush(76, 195, 138);

        private static Brush CreateNavBrush(byte r, byte g, byte b)
        {
            return CreateNavBrush(r, g, b, 255);
        }

        private static Brush CreateNavBrush(byte r, byte g, byte b, byte a)
        {
            var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brush.Freeze();
            return brush;
        }

        private Thread UpdateScreen_Thread;
        private Thread Ur_1_Thread;
        private Thread Ur_2_Thread;
        private Thread Qr_1_Thread;
        private Thread Qr_2_Thread;
        private Thread Socket_Thread;

        private volatile bool stopThread = false;
        //
        UR Ur1 = new UR();
        public static volatile bool Ur1_Connected;
        private int Mode_Run_1_Temp = 2011;
        private int Ur1_Control_Temp = 2011;
        //
        UR Ur2 = new UR();
        public static volatile bool Ur2_Connected;
        private int Mode_Run_2_Temp = 2011;
        // Serial
        private SerialPort _serialPort1;
        private SerialPort _serialPort2;
        public static volatile bool isSerialPort1Initialized = false;
        public static volatile bool isSerialPort2Initialized = false;
        //Socket
        public static volatile bool ConnectSocket = false;
        private volatile bool IsSendmac = false;
        //
        PLC plc = PLC.Instance;
        //
        private bool _plcWasConnected = true;
        private bool _plcLossLogged;
        private DateTime _plcDisconnectedAt = DateTime.MinValue;
        private int _lastErrorCode;
        private string _lastLoggedErrorContent;
        private DateTime _lastLoggedErrorAt = DateTime.MinValue;
        private bool flag_Send_QR1 = false;
        private bool flag_Send_QR2 = false;
        private bool _isWindowMaximized = false;
        private Rect _normalBounds;
        private bool _marqueeActive;
        private string _marqueeText;

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (IsInsideButton(e.OriginalSource as DependencyObject))
            {
                return;
            }

            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }

            if (e.LeftButton == MouseButtonState.Pressed)
            {
                if (_isWindowMaximized)
                {
                    ToggleMaximize();
                }

                try
                {
                    DragMove();
                }
                catch
                {
                    // Bỏ qua nếu chuột đã nhả trước khi DragMove.
                }
            }
        }

        private static bool IsInsideButton(DependencyObject source)
        {
            while (source != null)
            {
                if (source is Button)
                {
                    return true;
                }

                source = source is Visual || source is Visual3D
                    ? VisualTreeHelper.GetParent(source)
                    : LogicalTreeHelper.GetParent(source);
            }

            return false;
        }

        private void ToggleMaximize()
        {
            if (_isWindowMaximized)
            {
                _isWindowMaximized = false;
                Left = _normalBounds.Left;
                Top = _normalBounds.Top;
                Width = _normalBounds.Width;
                Height = _normalBounds.Height;
                bt_WinMaximize.Content = "\uE922";
                bt_WinMaximize.ToolTip = "Phóng to";
                return;
            }

            _normalBounds = new Rect(Left, Top, Width, Height);
            Rect workArea = SystemParameters.WorkArea;
            Left = workArea.Left;
            Top = workArea.Top;
            Width = workArea.Width;
            Height = workArea.Height;
            _isWindowMaximized = true;
            bt_WinMaximize.Content = "\uE923";
            bt_WinMaximize.ToolTip = "Thu nhỏ xuống";
        }
        public MainWindow()
        {
            InitializeComponent();
            Version appVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            tb_AppVersion.Text = "VERSION " + (appVersion != null ? appVersion.ToString(3) : "2.0.0");
            this.Loaded += new RoutedEventHandler(Window_Loaded);
            Ur_1_Thread = new Thread(new ThreadStart(Ur_1)) { IsBackground = true };
            Ur_2_Thread = new Thread(new ThreadStart(Ur_2)) { IsBackground = true };
            Qr_1_Thread = new Thread(new ThreadStart(Qr_1)) { IsBackground = true };
            Qr_2_Thread = new Thread(new ThreadStart(Qr_2)) { IsBackground = true };
            Socket_Thread = new Thread(new ThreadStart(Socket_)) { IsBackground = true };
            UpdateScreen_Thread = new Thread(new ThreadStart(UpdateScreen)) { IsBackground = true };
        }
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Màn 7 inch có thể nhỏ hơn khung thiết kế 1024x608 hoặc bị taskbar chiếm chỗ.
            // Màn HMI nhỏ (<=1100px bề ngang): đặt cửa sổ bằng đúng vùng làm việc để lấp đầy
            // màn hình, tránh khung cửa sổ nổi giữa màn với viền trống hai bên.
            // Màn lớn (desktop dev): giữ nguyên hành vi cũ, chỉ kẹp khi cửa sổ vượt quá màn.
            Rect workArea = SystemParameters.WorkArea;
            if (workArea.Width <= 1100 || workArea.Height <= 640)
            {
                Width = workArea.Width;
                Height = workArea.Height;
                Left = workArea.Left;
                Top = workArea.Top;
            }
            else
            {
                if (Width > workArea.Width) Width = workArea.Width;
                if (Height > workArea.Height) Height = workArea.Height;
                if (Left < workArea.Left) Left = workArea.Left;
                if (Top < workArea.Top) Top = workArea.Top;
                if (Left + Width > workArea.Right) Left = workArea.Right - Width;
                if (Top + Height > workArea.Bottom) Top = workArea.Bottom - Height;
            }

            Common.Init();
            plc.Start();
            //
            // Mặc định vào màn Tự Động khi mở app; từ đây bấm HOME để sang màn khác.
            ShowScreen(GetAutoScreen());
            //
            Ur_1_Thread.Start();
            Ur_2_Thread.Start();
            Qr_1_Thread.Start();
            Qr_2_Thread.Start();
            Socket_Thread.Start();
            UpdateScreen_Thread.Start();
            //

        }
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            stopThread = true;
            plc.Stop();
            Pannel_Monitor.Children.Clear();
            //
            List<Thread> threadsToClose = new List<Thread>
            {
                Ur_1_Thread,
                Ur_2_Thread,
                Qr_1_Thread,
                Qr_2_Thread,
                Socket_Thread,
                UpdateScreen_Thread
            };
            foreach (Thread thread in threadsToClose)
            {
                try
                {
                    if (thread != null && thread.IsAlive)
                    {
                        thread.Join(TimeSpan.FromSeconds(1));
                    }
                }
                catch
                {
                    // Thread đã kết thúc hoặc chưa từng được start.
                }
            }

            if (_serialPort1 != null && _serialPort1.IsOpen)
            {
                _serialPort1.Close();
            }
            if (_serialPort2 != null && _serialPort2.IsOpen)
            {
                _serialPort2.Close();
            }
        }

        private static void CloseUrConnection(ref ModbusTCPMaster client)
        {
            try
            {
                client?.Dispose();
            }
            catch
            {
                // Bỏ qua lỗi giải phóng kết nối cũ.
            }

            client = null;
        }

        private void Ur_1()
        {
            ModbusTCPMaster client = null;
            string connectedEndpoint = null;

            while (!stopThread)
            {
                try
                {
                    string endpoint = Common.IP_Robot_1 + ":" + Common.Port_Robot_1;
                    if (client == null || !client.IsConnected || connectedEndpoint != endpoint)
                    {
                        CloseUrConnection(ref client);
                        Ur1_Connected = false;
                        connectedEndpoint = endpoint;
                        Ur1.Connect_Ur(Common.IP_Robot_1, Common.Port_Robot_1, out client);
                        if (!Ur1.isConnect || client == null)
                        {
                            CloseUrConnection(ref client);
                            Ur1.isConnect = false;
                            Ur1_Connected = false;
                            connectedEndpoint = null;
                            Mode_Run_1_Temp = 2011;
                            Ur1_Control_Temp = 2011;
                            Thread.Sleep(1000);
                            continue;
                        }
                        Ur1_Connected = true;
                    }

                    // Giữ 1 kết nối Modbus TCP cố định, chỉ connect lại khi lỗi hoặc đổi IP/Port.
                    Data.Ur1 = Ur1.Data(Ur1.isConnect, client, 200, 4, (ushort)IPLC.Codition_RB1);
                    // Ghi PLC chỉ khi giá trị robot thực sự đổi (trước đây ghi lặp lại mỗi 200ms do reset Temp).
                    if (PLC.Isconnect == true && Ur1.isConnect == true)
                    {
                        if (Data.Ur1.Mode_Product != Mode_Run_1_Temp)
                        {
                            var data = new Dictionary<string, object>
                                {
                                    { "Mode_Run_1", Data.Ur1.Mode_Product == 2 ? 1 : 0 }
                                };
                            string jsonData = JsonConvert.SerializeObject(data);
                            plc.Write(jsonData);
                            Mode_Run_1_Temp = Data.Ur1.Mode_Product;
                        }
                        if (Data.Ur1.Ur_Control != Ur1_Control_Temp)
                        {
                            var data = new Dictionary<string, object>
                                {
                                    { "Ur_Control_1", Data.Ur1.Ur_Control }
                                };
                            string jsonData = JsonConvert.SerializeObject(data);
                            plc.Write(jsonData);
                            Ur1_Control_Temp = Data.Ur1.Ur_Control;
                        }
                    }
                    else
                    {
                        // Mất kết nối: để lần kết nối lại tự đồng bộ lại giá trị hiện tại.
                        Mode_Run_1_Temp = 2011;
                        Ur1_Control_Temp = 2011;
                    }
                    // HR200 giữ giá trị 0 sau khi ghi; chỉ ghi khi robot đang bật cờ cần xóa.
                    if (IPLC.Ur_Control_1 != 0 && Data.Ur1.Ur_Control != 0) client.WriteSingleRegister(1, 200, 0);
                    Thread.Sleep(100);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("UR1 error: " + ex.Message);
                    CloseUrConnection(ref client);
                    Ur1.isConnect = false;
                    Ur1_Connected = false;
                    connectedEndpoint = null;
                    Mode_Run_1_Temp = 2011;
                    Ur1_Control_Temp = 2011;
                    Thread.Sleep(1000);
                }
            }

            CloseUrConnection(ref client);
            Ur1_Connected = false;
        }

        private void Ur_2()
        {
            ModbusTCPMaster client = null;
            string connectedEndpoint = null;

            while (!stopThread)
            {
                try
                {
                    string endpoint = Common.IP_Robot_2 + ":" + Common.Port_Robot_2;
                    if (client == null || !client.IsConnected || connectedEndpoint != endpoint)
                    {
                        CloseUrConnection(ref client);
                        Ur2_Connected = false;
                        connectedEndpoint = endpoint;
                        Ur2.Connect_Ur(Common.IP_Robot_2, Common.Port_Robot_2, out client);
                        if (!Ur2.isConnect || client == null)
                        {
                            CloseUrConnection(ref client);
                            Ur2.isConnect = false;
                            Ur2_Connected = false;
                            connectedEndpoint = null;
                            Mode_Run_2_Temp = 2011;
                            Thread.Sleep(1000);
                            continue;
                        }
                        Ur2_Connected = true;
                    }

                    Data.Ur2 = Ur2.Data(Ur2.isConnect, client, 200, 4, (ushort)IPLC.Codition_RB1);
                    if (PLC.Isconnect == true && Ur2.isConnect == true)
                    {
                        if (Data.Ur2.Mode_Product != Mode_Run_2_Temp)
                        {
                            var data = new Dictionary<string, object>
                                {
                                    { "Mode_Run_2", Data.Ur2.Mode_Product == 2 ? 1 : 0 }
                                };
                            string jsonData = JsonConvert.SerializeObject(data);
                            plc.Write(jsonData);
                            Mode_Run_2_Temp = Data.Ur2.Mode_Product;
                        }
                    }
                    else
                    {
                        // Mất kết nối: để lần kết nối lại tự đồng bộ lại giá trị hiện tại.
                        Mode_Run_2_Temp = 2011;
                    }
                    Thread.Sleep(100);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("UR2 error: " + ex.Message);
                    CloseUrConnection(ref client);
                    Ur2.isConnect = false;
                    Ur2_Connected = false;
                    connectedEndpoint = null;
                    Mode_Run_2_Temp = 2011;
                    Thread.Sleep(1000);
                }
            }

            CloseUrConnection(ref client);
            Ur2_Connected = false;
        }
        private void Qr_1()
        {
            QrLoop(1);
        }

        private void Qr_2()
        {
            QrLoop(2);
        }

        private void QrLoop(int lineNo)
        {
            SerialPort port = lineNo == 1 ? _serialPort1 : _serialPort2;
            string openPortName = null;
            var buffer = new StringBuilder();

            while (!stopThread)
            {
                string desiredPort = lineNo == 1 ? Common.Port_QR_1 : Common.Port_QR_2;
                try
                {
                    if (port == null || !port.IsOpen || openPortName != desiredPort)
                    {
                        CloseQrPort(ref port, lineNo);
                        buffer.Clear();
                        openPortName = null;
                        if (string.IsNullOrWhiteSpace(desiredPort))
                        {
                            Thread.Sleep(500);
                            continue;
                        }

                        port = new SerialPort(desiredPort, 9600, Parity.None, 8, StopBits.One)
                        {
                            ReadTimeout = 50,
                            WriteTimeout = 500
                        };
                        port.Open();
                        openPortName = desiredPort;
                        SetQrPort(port, lineNo);
                        SetQrInitialized(lineNo, true);
                    }

                    try
                    {
                        // Đọc blocking có timeout thay vì spin BytesToRead + Sleep(1) 1000 lần/giây.
                        int value = port.ReadByte();
                        if (value == '\r' || value == '\n')
                        {
                            FlushQrBuffer(lineNo, buffer);
                        }
                        else
                        {
                            buffer.Append((char)value);
                        }
                    }
                    catch (TimeoutException)
                    {
                        // Scanner không gửi newline: sau 50ms không có byte mới thì chốt frame.
                        FlushQrBuffer(lineNo, buffer);
                    }
                }
                catch (Exception ex)
                {
                    if (!stopThread)
                    {
                        Debug.WriteLine($"QR{lineNo} error: {ex.Message}");
                    }
                    CloseQrPort(ref port, lineNo);
                    openPortName = null;
                    buffer.Clear();
                    if (!stopThread)
                    {
                        Thread.Sleep(1000);
                    }
                }
            }

            CloseQrPort(ref port, lineNo);
        }

        private static void FlushQrBuffer(int lineNo, StringBuilder buffer)
        {
            if (buffer.Length == 0)
            {
                return;
            }

            string code = buffer.ToString();
            buffer.Clear();
            if (lineNo == 1)
            {
                Common.DataQR1 = code;
            }
            else
            {
                Common.DataQR2 = code;
            }
        }

        private void SetQrPort(SerialPort port, int lineNo)
        {
            if (lineNo == 1)
            {
                _serialPort1 = port;
            }
            else
            {
                _serialPort2 = port;
            }
        }

        private static void SetQrInitialized(int lineNo, bool value)
        {
            if (lineNo == 1)
            {
                isSerialPort1Initialized = value;
            }
            else
            {
                isSerialPort2Initialized = value;
            }
        }

        private void CloseQrPort(ref SerialPort port, int lineNo)
        {
            SerialPort closing = port ?? (lineNo == 1 ? _serialPort1 : _serialPort2);
            port = null;
            SetQrPort(null, lineNo);
            SetQrInitialized(lineNo, false);
            if (closing == null)
            {
                return;
            }

            try
            {
                if (closing.IsOpen)
                {
                    closing.Close();
                }
            }
            catch
            {
                // Bỏ qua lỗi đóng cổng COM.
            }

            try
            {
                closing.Dispose();
            }
            catch
            {
                // Bỏ qua lỗi dispose cổng COM.
            }
        }
        private static void DisposeSocket(ref SocketIO socket)
        {
            if (socket == null)
            {
                return;
            }

            try
            {
                socket.Dispose();
            }
            catch
            {
                // Bỏ qua lỗi giải phóng socket cũ.
            }

            socket = null;
        }

        private async void Socket_()
        {
            SocketIO socket = null;
            string socketEndpoint = null;

            while (!stopThread)
            {
                try
                {
                    if (IPLC.X[21] == false) flag_Send_QR1 = false;
                    if (IPLC.X[39] == false) flag_Send_QR2 = false;

                    string host_socket = "http://" + Common.IP_Server + ":" + Common.Port_Server;

                    if (!ConnectSocket || socket == null)
                    {
                        // Chỉ tạo mới + connect lại khi đang mất kết nối; giải phóng socket cũ trước khi tạo mới.
                        DisposeSocket(ref socket);
                        socketEndpoint = host_socket;
                        socket = new SocketIO(host_socket);
                        // Đăng ký một lần khi tạo socket, không cộng dồn handler mỗi vòng lặp.
                        socket.OnConnected += (eventSender, eventArgs) =>
                        {
                            ConnectSocket = true;
                        };
                        socket.OnDisconnected += (eventSender, eventArgs) =>
                        {
                            ConnectSocket = false;
                            IsSendmac = false;
                        };
                        await socket.ConnectAsync();
                        ConnectSocket = true;
                    }
                    else if (socketEndpoint != host_socket)
                    {
                        // Đổi địa chỉ server trong Setting: đóng kết nối cũ, vòng sau kết nối lại.
                        DisposeSocket(ref socket);
                        socketEndpoint = null;
                        ConnectSocket = false;
                        IsSendmac = false;
                    }
                    else
                    {
                        if (IsSendmac == false)
                        {
                            var mac = new
                            {
                                mac = Common.GetMacAddress(),
                            };
                            await socket.EmitAsync("connect-machine", mac);
                            ConnectSocket = true;
                            IsSendmac = true;
                        }
                        if (Common.DataQR1 != Common.DataQR1_ && Common.DataQR1.Length >= 6 && Common.DataQR1.Length < 10 && flag_Send_QR1 == false && IPLC.X[21] == true)
                        {
                            var data = new
                            {
                                mac = Common.GetMacAddress(),
                                ip = Common.ID_Robot_1,
                                box_id = Common.DataQR1,
                            };
                            await socket.EmitAsync("box-running", data);
                            Common.DataQR1_ = Common.DataQR1;
                            flag_Send_QR1 = true;
                        }
                        if (Common.DataQR2 != Common.DataQR2_ && Common.DataQR2.Length >= 5 && Common.DataQR2.Length < 10 && flag_Send_QR2 == false && IPLC.X[39] == true)
                        {
                            var data = new
                            {
                                mac = Common.GetMacAddress(),
                                ip = Common.ID_Robot_2,
                                box_id = Common.DataQR2,
                            };
                            await socket.EmitAsync("box-running", data);
                            Common.DataQR2_ = Common.DataQR2;
                            flag_Send_QR2 = true;
                        }
                    }

                    Thread.Sleep(200);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Socket error: " + ex.Message);
                    DisposeSocket(ref socket);
                    socketEndpoint = null;
                    ConnectSocket = false;
                    IsSendmac = false;
                    Thread.Sleep(1000);
                }
            }

            DisposeSocket(ref socket);
            ConnectSocket = false;
            IsSendmac = false;
        }

        private void UpdateScreen()
        {
            while (!stopThread)
            {
                bool plcOn = PLC.Isconnect;

                // Chỉ ghi 1 lần cho mỗi lần mất kết nối PLC, chờ 1s để tránh ghi nhầm do nhiễu 1 vòng poll.
                if (!plcOn)
                {
                    if (_plcWasConnected)
                    {
                        _plcWasConnected = false;
                        _plcDisconnectedAt = DateTime.Now;
                        _plcLossLogged = false;
                    }

                    if (!_plcLossLogged && (DateTime.Now - _plcDisconnectedAt).TotalSeconds >= 1.0)
                    {
                        TryLogError("Mất kết nối PLC", DateTime.Now);
                        _plcLossLogged = true;
                    }
                }
                else
                {
                    _plcWasConnected = true;
                    _plcDisconnectedAt = DateTime.MinValue;
                    _plcLossLogged = false;
                }

                int errorCode = IPLC.List_Error;
                if (errorCode > 0)
                {
                    if (errorCode != _lastErrorCode)
                    {
                        _lastErrorCode = errorCode;
                        string content = (AppDatabase.GetErrorContent(errorCode) ?? "").Replace("\r", "").Replace("\n", "");
                        TryLogError(content, DateTime.Now);
                    }
                }
                else
                {
                    _lastErrorCode = 0;
                }
                
                string dayNow = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                bool autoMode = IPLC.S_AM;
                bool isError = !plcOn || IPLC.List_Error > 0;
                string errorText;
                if (!plcOn)
                {
                    errorText = "Mất kết nối PLC";
                }
                else if (IPLC.List_Error > 0)
                {
                    string content = (AppDatabase.GetErrorContent(IPLC.List_Error) ?? "").Replace("\r", "").Replace("\n", "");
                    errorText = content;
                }
                else
                {
                    errorText = "Hệ Thống Không Lỗi";
                }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!Equals(lb_DayNow.Content, dayNow)) lb_DayNow.Content = dayNow;
                    UpdateHeaderStatus(autoMode, isError, errorText);
                }));
                
                Thread.Sleep(500);

            }
        }
        private bool TryLogError(string content, DateTime time)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                content = "Lỗi PLC";
            }
            content = content.Trim();

            // Chống lưu lặp cùng một nội dung lỗi trong thời gian ngắn (30 giây).
            if (string.Equals(_lastLoggedErrorContent, content, StringComparison.Ordinal)
                && (time - _lastLoggedErrorAt).TotalSeconds < 30)
            {
                return false;
            }

            _lastLoggedErrorContent = content;
            _lastLoggedErrorAt = time;
            AppDatabase.AddErrorHistory(content, time.ToString("dd/MM/yyyy HH:mm:ss"));
            return true;
        }

        private void UpdateHeaderStatus(bool autoMode, bool isError, string errorText)
        {
            Brush modeBg = autoMode ? HdrOkChipBg : HdrManualChipBg;
            Brush modeFg = autoMode ? HdrOkChipFg : HdrManualChipFg;
            Brush modeBorder = autoMode ? HdrOkChipBorder : HdrManualChipBorder;
            if (!ReferenceEquals(bd_Mode.Background, modeBg)) bd_Mode.Background = modeBg;
            if (!ReferenceEquals(bd_Mode.BorderBrush, modeBorder)) bd_Mode.BorderBrush = modeBorder;
            if (!ReferenceEquals(tb_Mode.Foreground, modeFg)) tb_Mode.Foreground = modeFg;
            string modeLabel = autoMode ? "TỰ ĐỘNG" : "BẰNG TAY";
            if (tb_Mode.Text != modeLabel) tb_Mode.Text = modeLabel;

            Brush errorBg = isError ? HdrErrorBgBrush : HdrOkBgBrush;
            if (!ReferenceEquals(bd_Error_Status.Background, errorBg)) bd_Error_Status.Background = errorBg;
            Brush errorBorder = isError ? HdrErrorBorderBrush : HdrOkBorderBrush;
            if (!ReferenceEquals(bd_Error_Status.BorderBrush, errorBorder)) bd_Error_Status.BorderBrush = errorBorder;
            Brush errorFg = isError ? HdrTextRedBrush : HdrTextGreenBrush;
            if (!ReferenceEquals(lb_Error_Status.Foreground, errorFg)) lb_Error_Status.Foreground = errorFg;
            UpdateErrorBannerText(isError, errorText);
        }

        private void UpdateErrorBannerText(bool isError, string errorText)
        {
            bool textChanged = !Equals(lb_Error_Status.Content, errorText);
            if (textChanged)
            {
                lb_Error_Status.Content = errorText;
                lb_Error_Status.ToolTip = errorText;
            }

            if (isError)
            {
                if (!_marqueeActive || textChanged)
                {
                    StartErrorMarquee(errorText);
                }
            }
            else if (_marqueeActive || textChanged)
            {
                StopErrorMarquee();
            }
        }

        private void StartErrorMarquee(string text)
        {
            double hostWidth = ErrorMarqueeHost.ActualWidth;
            if (hostWidth <= 0)
            {
                hostWidth = bd_Error_Status.ActualWidth - 2;
            }
            if (hostWidth <= 0)
            {
                _marqueeActive = false;
                return;
            }

            tt_ErrorStatus.BeginAnimation(TranslateTransform.XProperty, null);
            lb_Error_Status.HorizontalAlignment = HorizontalAlignment.Left;
            lb_Error_Status.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double textWidth = Math.Max(1, lb_Error_Status.DesiredSize.Width);
            double distance = hostWidth + textWidth + 20;
            double seconds = Math.Max(4, distance / 90.0);

            var animation = new DoubleAnimation
            {
                From = hostWidth,
                To = -textWidth - 10,
                Duration = TimeSpan.FromSeconds(seconds),
                RepeatBehavior = RepeatBehavior.Forever
            };
            tt_ErrorStatus.BeginAnimation(TranslateTransform.XProperty, animation);
            _marqueeActive = true;
            _marqueeText = text;
        }

        private void StopErrorMarquee()
        {
            tt_ErrorStatus.BeginAnimation(TranslateTransform.XProperty, null);
            tt_ErrorStatus.X = 0;
            lb_Error_Status.HorizontalAlignment = HorizontalAlignment.Center;
            _marqueeActive = false;
            _marqueeText = null;
        }

        private Home_Screen GetHomeScreen()
        {
            if (_homeScreen != null)
            {
                return _homeScreen;
            }

            _homeScreen = new Home_Screen();
            _homeScreen.AutoRequested += (sender, args) => ShowScreen(GetAutoScreen());
            _homeScreen.ManualRequested += (sender, args) => ShowScreen(GetManualScreen());
            _homeScreen.GpioRequested += (sender, args) => ShowScreen(GetGpioScreen());
            _homeScreen.HistoryRequested += (sender, args) => ShowScreen(GetHistoryScreen());
            _homeScreen.SettingRequested += (sender, args) => ShowScreen(GetSettingScreen());
            return _homeScreen;
        }

        private void Home_Click(object sender, RoutedEventArgs e)
        {
            ShowScreen(GetHomeScreen());
        }

        private Auto_Screen GetAutoScreen()
        {
            return _autoScreen ??= new Auto_Screen();
        }

        private Manual_Screen GetManualScreen()
        {
            return _manualScreen ??= new Manual_Screen();
        }

        private History_Log_Screen GetHistoryScreen()
        {
            return _historyScreen ??= new History_Log_Screen();
        }

        private Setting_Screen GetSettingScreen()
        {
            return _settingScreen ??= new Setting_Screen();
        }

        private GPIO GetGpioScreen()
        {
            return _gpioScreen ??= new GPIO();
        }

        private void ShowScreen(UserControl screen)
        {
            // Nút HOME trên header: đang ở Home thì tô nhấn mạnh, ở màn con thì là nút quay về.
            bool homeActive = ReferenceEquals(screen, _homeScreen);
            Brush homeBackground = homeActive ? NavActiveBrush : NavInactiveBrush;
            Brush homeForeground = homeActive ? NavActiveForeground : NavInactiveForeground;
            Brush homeBorder = homeActive ? NavActiveBorderBrush : NavInactiveBorderBrush;
            if (!ReferenceEquals(bt_Home.Background, homeBackground))
            {
                bt_Home.Background = homeBackground;
            }
            if (!ReferenceEquals(bt_Home.Foreground, homeForeground))
            {
                bt_Home.Foreground = homeForeground;
            }
            if (!ReferenceEquals(bt_Home.BorderBrush, homeBorder))
            {
                bt_Home.BorderBrush = homeBorder;
            }

            if (ReferenceEquals(_currentScreen, screen) && Pannel_Monitor.Children.Contains(screen))
            {
                return; // Đang đứng sẵn ở màn này: không clear/add lại để khỏi Unloaded/Loaded thừa.
            }

            // Bỏ màn cũ khỏi cây hiển thị -> màn cũ nhận Unloaded và dừng timer của nó.
            Pannel_Monitor.Children.Clear();
            _currentScreen = screen;
            Pannel_Monitor.Children.Add(screen);
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            ResetError();
        }

        private void ResetError()
        {
            var data = new Dictionary<string, object>
                        {
                            { "Reset_Error", true }
                        };
            string jsonData = JsonConvert.SerializeObject(data);
            plc.Write(jsonData);
        }
    }
}
