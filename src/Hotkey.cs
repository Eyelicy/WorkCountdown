using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace WorkCountdown
{
    /// <summary>全局快捷键：修饰键 + 主键，可序列化为配置文本。</summary>
    internal class Hotkey
    {
        public const int Alt = 0x0001;
        public const int Control = 0x0002;
        public const int Shift = 0x0004;
        public const int NoRepeat = 0x4000; // MOD_NOREPEAT

        public int Modifiers;
        public int Key; // Keys 枚举值

        public Hotkey()
        {
        }

        public Hotkey(int modifiers, int key)
        {
            Modifiers = modifiers;
            Key = key;
        }

        public bool IsEmpty
        {
            get { return Key == 0; }
        }

        /// <summary>界面显示文本，例如「Ctrl + Alt + D」。</summary>
        public string Display
        {
            get
            {
                if (Key == 0) return "";
                StringBuilder sb = new StringBuilder();
                if ((Modifiers & Control) != 0) sb.Append("Ctrl + ");
                if ((Modifiers & Alt) != 0) sb.Append("Alt + ");
                if ((Modifiers & Shift) != 0) sb.Append("Shift + ");
                sb.Append(KeyName(Key));
                return sb.ToString();
            }
        }

        /// <summary>写入配置文件的文本，例如「Ctrl+Alt+D」。</summary>
        public string ConfigText
        {
            get
            {
                if (Key == 0) return "";
                StringBuilder sb = new StringBuilder();
                if ((Modifiers & Control) != 0) sb.Append("Ctrl+");
                if ((Modifiers & Alt) != 0) sb.Append("Alt+");
                if ((Modifiers & Shift) != 0) sb.Append("Shift+");
                sb.Append(((Keys)Key).ToString());
                return sb.ToString();
            }
        }

        public static Hotkey Parse(string text)
        {
            Hotkey hotkey = new Hotkey();
            if (text == null) return hotkey;
            string[] parts = text.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0) continue;
                string low = part.ToLowerInvariant();
                if (low == "ctrl" || low == "control")
                {
                    hotkey.Modifiers |= Control;
                    continue;
                }
                if (low == "alt")
                {
                    hotkey.Modifiers |= Alt;
                    continue;
                }
                if (low == "shift")
                {
                    hotkey.Modifiers |= Shift;
                    continue;
                }
                try
                {
                    Keys key = (Keys)Enum.Parse(typeof(Keys), part, true);
                    hotkey.Key = (int)key;
                }
                catch
                {
                    return new Hotkey();
                }
            }
            if (hotkey.Key == 0) hotkey.Modifiers = 0;
            return hotkey;
        }

        public static bool IsModifierKey(Keys key)
        {
            return key == Keys.ControlKey || key == Keys.LControlKey || key == Keys.RControlKey ||
                   key == Keys.ShiftKey || key == Keys.LShiftKey || key == Keys.RShiftKey ||
                   key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu ||
                   key == Keys.LWin || key == Keys.RWin;
        }

        /// <summary>至少需要一个修饰键（F1–F24 可单独使用），且不能是 Esc / Delete / Backspace。</summary>
        public static bool IsValid(Keys key, int modifiers)
        {
            if (IsModifierKey(key)) return false;
            if (key == Keys.Escape || key == Keys.Delete || key == Keys.Back) return false;
            if (modifiers != 0) return true;
            return key >= Keys.F1 && key <= Keys.F24;
        }

        private static string KeyName(int key)
        {
            Keys k = (Keys)key;
            if (k >= Keys.D0 && k <= Keys.D9) return ((int)k - (int)Keys.D0).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "小键盘" + ((int)k - (int)Keys.NumPad0);
            switch (k)
            {
                case Keys.Space: return "空格";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "=";
                case Keys.OemQuestion: return "/";
                case Keys.OemSemicolon: return ";";
                case Keys.OemQuotes: return "'";
                case Keys.OemOpenBrackets: return "[";
                case Keys.OemCloseBrackets: return "]";
                case Keys.OemPipe: return "\\";
                case Keys.Oemtilde: return "`";
                case Keys.Up: return "↑";
                case Keys.Down: return "↓";
                case Keys.Left: return "←";
                case Keys.Right: return "→";
                default: return k.ToString();
            }
        }
    }

    /// <summary>隐藏窗口：只用来接收全局快捷键的 WM_HOTKEY 消息。</summary>
    internal class HotkeyForm : Form
    {
        public const int WM_HOTKEY = 0x0312;

        public event EventHandler HotkeyPressed;

        public HotkeyForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-4000, -4000);
            Size = new Size(1, 1);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                if (HotkeyPressed != null) HotkeyPressed(this, EventArgs.Empty);
                return;
            }
            base.WndProc(ref m);
        }
    }
}
