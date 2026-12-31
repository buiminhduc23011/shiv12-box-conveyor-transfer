using System.Windows.Controls;
using System.Windows.Media;

namespace Conv_TF_UI
{
    public class Update_Screen
    {
        // Brush dùng chung, freeze để WPF không tạo/invalidate lại mỗi lần tick.
        private static readonly Brush WhiteBrush = CreateBrush(255, 255, 255);
        private static readonly Brush TextPrimaryBrush = CreateBrush(31, 41, 51);
        private static readonly Brush TextSecondaryBrush = CreateBrush(100, 116, 139);

        private static readonly Brush ActiveBlueBrush = CreateBrush(96, 124, 150);
        private static readonly Brush ActiveBlueBorderBrush = CreateBrush(76, 104, 128);
        private static readonly Brush InactiveButtonBrush = CreateBrush(248, 250, 252);
        private static readonly Brush InactiveBorderBrush = CreateBrush(166, 176, 186);

        private static readonly Brush IoOnBrush = CreateBrush(84, 118, 98);
        private static readonly Brush IoOnBorderBrush = CreateBrush(66, 94, 78);
        private static readonly Brush IoOffBrush = CreateBrush(241, 245, 249);
        private static readonly Brush IoOffBorderBrush = CreateBrush(203, 213, 225);

        private static readonly Brush ConnectedBgBrush = CreateBrush(231, 238, 233);
        private static readonly Brush ConnectedFgBrush = CreateBrush(84, 118, 98);
        private static readonly Brush ConnectedBorderBrush = CreateBrush(168, 192, 178);
        private static readonly Brush DisconnectedBgBrush = CreateBrush(242, 230, 230);
        private static readonly Brush DisconnectedFgBrush = CreateBrush(168, 90, 90);
        private static readonly Brush DisconnectedBorderBrush = CreateBrush(214, 178, 178);

        private static Brush CreateBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static void ApplyButton(Button button, Brush background, Brush foreground, Brush border)
        {
            if (!ReferenceEquals(button.Background, background))
            {
                button.Background = background;
            }
            if (!ReferenceEquals(button.Foreground, foreground))
            {
                button.Foreground = foreground;
            }
            if (!ReferenceEquals(button.BorderBrush, border))
            {
                button.BorderBrush = border;
            }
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
            ApplyButton(button,
                Status ? ActiveBlueBrush : InactiveButtonBrush,
                Status ? WhiteBrush : TextPrimaryBrush,
                Status ? ActiveBlueBorderBrush : InactiveBorderBrush);
        }

        public void Inout(Button button, bool Status)
        {
            ApplyButton(button,
                Status ? IoOnBrush : IoOffBrush,
                Status ? WhiteBrush : TextSecondaryBrush,
                Status ? IoOnBorderBrush : IoOffBorderBrush);
        }

        public void Lable(Label lable, bool Status)
        {
            SetBackground(lable, Status ? IoOnBrush : WhiteBrush);
        }

        public void bt_Blue(Button button, bool Status, bool Reverse)
        {
            bool active = Reverse ? !Status : Status;
            ApplyButton(button,
                active ? ActiveBlueBrush : InactiveButtonBrush,
                active ? WhiteBrush : TextPrimaryBrush,
                active ? ActiveBlueBorderBrush : InactiveBorderBrush);
        }

        public void IO(Button button, bool Status)
        {
            ApplyButton(button,
                Status ? IoOnBrush : IoOffBrush,
                Status ? WhiteBrush : TextSecondaryBrush,
                Status ? IoOnBorderBrush : IoOffBorderBrush);
        }

        public void bt_Isconnect(Button button, bool Status)
        {
            ApplyButton(button,
                Status ? ConnectedBgBrush : DisconnectedBgBrush,
                Status ? ConnectedFgBrush : DisconnectedFgBrush,
                Status ? ConnectedBorderBrush : DisconnectedBorderBrush);
        }
    }
}
