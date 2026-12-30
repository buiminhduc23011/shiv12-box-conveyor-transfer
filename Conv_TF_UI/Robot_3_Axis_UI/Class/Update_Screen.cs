using System.Windows.Controls;
using System.Windows.Media;

namespace Conv_TF_UI
{
    public class Update_Screen
    {
        // Brush dùng chung, freeze để WPF không tạo/invalidate lại mỗi lần tick.
        private static readonly Brush WhiteBrush = CreateBrush(255, 255, 255);
        private static readonly Brush ActiveBlueBrush = CreateBrush(100, 149, 237);
        private static readonly Brush GreenBrush = CreateBrush(0, 255, 0);
        private static readonly Brush ConnectedBrush = CreateBrush(0, 255, 127);
        private static readonly Brush DisconnectedBrush = CreateBrush(255, 0, 0);

        private static Brush CreateBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static void SetBackground(Control control, Brush brush)
        {
            if (!ReferenceEquals(control.Background, brush))
            {
                control.Background = brush;
            }
        }

        public void bt_Green(Button button, bool Status)
        {
            SetBackground(button, Status ? ActiveBlueBrush : WhiteBrush);
        }

        public void Inout(Button button, bool Status)
        {
            SetBackground(button, Status ? GreenBrush : WhiteBrush);
        }

        public void Lable(Label lable, bool Status)
        {
            SetBackground(lable, Status ? GreenBrush : WhiteBrush);
        }

        public void bt_Blue(Button button, bool Status, bool Reverse)
        {
            bool active = Reverse ? !Status : Status;
            SetBackground(button, active ? ActiveBlueBrush : WhiteBrush);
        }

        public void IO(Button button, bool Status)
        {
            SetBackground(button, Status ? ActiveBlueBrush : WhiteBrush);
        }

        public void bt_Isconnect(Button button, bool Status)
        {
            SetBackground(button, Status ? ConnectedBrush : DisconnectedBrush);
        }
    }
}
