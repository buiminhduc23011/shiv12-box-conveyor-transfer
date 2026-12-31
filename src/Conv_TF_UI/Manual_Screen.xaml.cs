using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;
using System.Text.Json;
using System.IO;
using System.Windows.Media;
using System.Configuration;

namespace Conv_TF_UI
{
    /// <summary>
    /// Interaction logic for Manual_Screen.xaml
    /// </summary>
    public partial class Manual_Screen : UserControl
    {
        private M_Cum1 M1;
        private M_Cum2 M2;
        private M_Cum3 M3;

        private M_Cum1 GetCum1() => M1 ??= new M_Cum1();
        private M_Cum2 GetCum2() => M2 ??= new M_Cum2();
        private M_Cum3 GetCum3() => M3 ??= new M_Cum3();

        private static readonly Brush TabActiveBrush = CreateTabBrush(96, 124, 150);
        private static readonly Brush TabActiveBorderBrush = CreateTabBrush(76, 104, 128);
        private static readonly Brush TabActiveForeground = CreateTabBrush(255, 255, 255);
        private static readonly Brush TabInactiveBrush = CreateTabBrush(255, 255, 255);
        private static readonly Brush TabInactiveBorderBrush = CreateTabBrush(166, 176, 186);
        private static readonly Brush TabInactiveForeground = CreateTabBrush(51, 65, 85);

        private static Brush CreateTabBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        public Manual_Screen()
        {
            InitializeComponent();
            Loaded += Manual_Screen_Loaded;
            Unloaded += Manual_Screen_Unloaded;
        }
        private void Manual_Screen_Loaded(object sender, RoutedEventArgs e)
        {
            SelectTab(bt_Cum1, GetCum1());
        }
        private void Manual_Screen_Unloaded(object sender, RoutedEventArgs e)
        {
            Manual_Monitor.Children.Clear();
        }

        private void SelectTab(Button activeButton, UserControl screen)
        {
            StyleTab(bt_Cum1, ReferenceEquals(activeButton, bt_Cum1));
            StyleTab(bt_Cum2, ReferenceEquals(activeButton, bt_Cum2));
            StyleTab(bt_CumHoanThanh, ReferenceEquals(activeButton, bt_CumHoanThanh));
            Manual_Monitor.Children.Clear();
            Manual_Monitor.Children.Add(screen);
        }

        private static void StyleTab(Button button, bool active)
        {
            button.Background = active ? TabActiveBrush : TabInactiveBrush;
            button.Foreground = active ? TabActiveForeground : TabInactiveForeground;
            button.BorderBrush = active ? TabActiveBorderBrush : TabInactiveBorderBrush;
        }

        private void bt_Cum1_Click(object sender, RoutedEventArgs e)
        {
            SelectTab(bt_Cum1, GetCum1());
        }

        private void bt_Cum2_Click(object sender, RoutedEventArgs e)
        {
            SelectTab(bt_Cum2, GetCum2());
        }

        private void bt_CumHoanThanh_Click(object sender, RoutedEventArgs e)
        {
            SelectTab(bt_CumHoanThanh, GetCum3());
        }
    }
}
