using System;
using System.Windows;
using System.Windows.Controls;

namespace Conv_TF_UI
{
    public partial class Home_Screen : UserControl
    {
        public event EventHandler AutoRequested;
        public event EventHandler ManualRequested;
        public event EventHandler GpioRequested;
        public event EventHandler HistoryRequested;
        public event EventHandler SettingRequested;

        public Home_Screen()
        {
            InitializeComponent();
        }

        private void Auto_Click(object sender, RoutedEventArgs e) => AutoRequested?.Invoke(this, EventArgs.Empty);
        private void Manual_Click(object sender, RoutedEventArgs e) => ManualRequested?.Invoke(this, EventArgs.Empty);
        private void Gpio_Click(object sender, RoutedEventArgs e) => GpioRequested?.Invoke(this, EventArgs.Empty);
        private void History_Click(object sender, RoutedEventArgs e) => HistoryRequested?.Invoke(this, EventArgs.Empty);
        private void Setting_Click(object sender, RoutedEventArgs e) => SettingRequested?.Invoke(this, EventArgs.Empty);
    }
}
