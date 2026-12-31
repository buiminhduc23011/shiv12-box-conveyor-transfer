using System.Windows.Controls;
using System.Windows.Media;

namespace Conv_TF_UI
{
    public class Update_Screen
    {
        // Brush dùng chung, freeze để WPF không tạo/invalidate lại mỗi lần tick.
        private static readonly Brush WhiteBrush = CreateBrush(255, 255, 255);
        private static readonly Brush AccentTextBrush = CreateBrush(255, 255, 255);
        private static readonly Brush TextPrimaryBrush = CreateBrush(237, 242, 247);
        private static readonly Brush TextSecondaryBrush = CreateBrush(207, 218, 229);

        private static readonly Brush ActiveBlueBrush = CreateBrush(75, 154, 214);
        private static readonly Brush ActiveBlueBorderBrush = CreateBrush(51, 119, 173);
        private static readonly Brush InactiveButtonBrush = CreateBrush(42, 61, 82);
        private static readonly Brush InactiveBorderBrush = CreateBrush(70, 94, 120);

        private static readonly Brush IoOnBrush = CreateBrush(76, 195, 138);
        private static readonly Brush IoOnFgBrush = CreateBrush(16, 40, 28);
        private static readonly Brush IoOnBorderBrush = CreateBrush(52, 150, 107);
        private static readonly Brush IoOffBrush = CreateBrush(44, 61, 80);
        private static readonly Brush IoOffFgBrush = CreateBrush(157, 177, 196);
        private static readonly Brush IoOffBorderBrush = CreateBrush(70, 94, 120);

        private static readonly Brush ConnectedBgBrush = CreateBrush(31, 58, 46);
        private static readonly Brush ConnectedFgBrush = CreateBrush(76, 195, 138);
        private static readonly Brush ConnectedBorderBrush = CreateBrush(62, 122, 93);
        private static readonly Brush DisconnectedBgBrush = CreateBrush(67, 38, 42);
        private static readonly Brush DisconnectedFgBrush = CreateBrush(240, 122, 114);
        private static readonly Brush DisconnectedBorderBrush = CreateBrush(122, 66, 66);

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
                Status ? AccentTextBrush : TextPrimaryBrush,
                Status ? ActiveBlueBorderBrush : InactiveBorderBrush);
        }

        public void Inout(Button button, bool Status)
        {
            ApplyButton(button,
                Status ? IoOnBrush : IoOffBrush,
                Status ? IoOnFgBrush : IoOffFgBrush,
                Status ? IoOnBorderBrush : IoOffBorderBrush);
        }

        public void Lable(Label lable, bool Status)
        {
            SetBackground(lable, Status ? IoOnBrush : InactiveButtonBrush);
        }

        public void bt_Blue(Button button, bool Status, bool Reverse)
        {
            bool active = Reverse ? !Status : Status;
            ApplyButton(button,
                active ? ActiveBlueBrush : InactiveButtonBrush,
                active ? AccentTextBrush : TextPrimaryBrush,
                active ? ActiveBlueBorderBrush : InactiveBorderBrush);
        }

        public void IO(Button button, bool Status)
        {
            ApplyButton(button,
                Status ? IoOnBrush : IoOffBrush,
                Status ? IoOnFgBrush : IoOffFgBrush,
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
