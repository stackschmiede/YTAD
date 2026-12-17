using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace YTPD
{
    // Colors, fonts and sizes of the whole app, in one place: no other file sets a color.
    // Follows the light/dark setting of Windows (read once at start). In high contrast mode it uses the system colors.
    // For testing, the environment variable YTAD_THEME=light|dark|contrast overrides the Windows setting
    // (contrast = the high contrast code path, with the current system colors).
    internal static class Theme
    {
        private static readonly string Wanted = Environment.GetEnvironmentVariable("YTAD_THEME")?.ToLowerInvariant() ?? "";
        public static readonly bool HighContrast = SystemInformation.HighContrast || Wanted == "contrast";
        public static readonly bool Dark = !HighContrast && IsDarkModeWanted();
        public static readonly Palette Colors = HighContrast ? Palette.HighContrastColors() : Dark ? Palette.DarkColors : Palette.LightColors;

        public static readonly Font Font = new("Segoe UI", 9F);
        public static readonly Font Strong = SemiBold(9F);
        public static readonly Font Title = SemiBold(12F);

        private static bool IsDarkModeWanted()
        {
            if (Wanted == "dark") return true;
            if (Wanted == "light") return false;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
            }
            catch (Exception)
            {
                return false; // only the look depends on it
            }
        }

        private static Font SemiBold(float size)
        {
            var font = new Font("Segoe UI Semibold", size);
            if (font.Name == "Segoe UI Semibold") return font;
            font.Dispose();
            return new Font("Segoe UI", size, FontStyle.Bold);
        }

        // sizes are given for 100 % (96 dpi) and grow with the display scaling
        public static int Px(Control c, int px) => (int)Math.Round(px * c.DeviceDpi / 96f);
        public static float Px(Control c, float px) => px * c.DeviceDpi / 96f;

        // window colors, dark title bar and the look of plain text boxes
        public static void Apply(Form form)
        {
            form.BackColor = Colors.Window;
            form.ForeColor = Colors.Text;
            form.HandleCreated += (_, _) => SetTitleBar(form);
            if (form.IsHandleCreated) SetTitleBar(form);
            ApplyToChildren(form);
        }

        private static void ApplyToChildren(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is ThemedTextBox) continue; // colors itself
                if (c is TextBox box)
                {
                    // borderless text boxes are read-only texts on the window, the others are fields
                    box.BackColor = box.BorderStyle == BorderStyle.None ? parent.BackColor : Colors.Surface;
                    box.ForeColor = Colors.Text;
                }
                ApplyToChildren(c);
            }
        }

        private static void SetTitleBar(Form form)
        {
            if (!Dark) return;
            int on = 1;
            try
            {
                DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int));
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                // older Windows: light title bar, nothing else changes
            }
        }

        public static void SetDarkScrollBars(Control c)
        {
            if (!Dark) return;
            try
            {
                SetWindowTheme(c.Handle, "DarkMode_Explorer", null);
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
            }
        }

        public static void StyleMenu(ToolStripDropDownMenu menu)
        {
            if (HighContrast) return; // the system renderer already uses the high contrast colors
            menu.Renderer = new MenuRenderer();
            menu.ShowImageMargin = false;
            menu.BackColor = Colors.Surface;
            menu.ForeColor = Colors.Text;
            menu.Padding = new Padding(Px(menu, 4));
            foreach (ToolStripItem item in menu.Items)
            {
                item.ForeColor = Colors.Text;
                if (item is ToolStripMenuItem) item.Padding = new Padding(Px(menu, 8), Px(menu, 5), Px(menu, 8), Px(menu, 5));
            }
        }

        public static ToolTip CreateToolTip(IContainer container)
        {
            var tip = new ToolTip(container);
            if (HighContrast) return tip;
            tip.OwnerDraw = true;
            tip.Popup += (_, e) =>
            {
                if (e.AssociatedControl == null) return;
                var c = e.AssociatedControl;
                Size text = TextRenderer.MeasureText(tip.GetToolTip(c), Font);
                e.ToolTipSize = new Size(text.Width + Px(c, 16), text.Height + Px(c, 10));
            };
            tip.Draw += (_, e) =>
            {
                e.Graphics.Clear(Colors.Surface);
                using (var pen = new Pen(Colors.ControlBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
                }
                TextRenderer.DrawText(e.Graphics, e.ToolTipText, Font, e.Bounds, Colors.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            };
            return tip;
        }

        // ----- drawing -----

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color color)
        {
            using var path = RoundRect(r, radius);
            using var brush = new SolidBrush(color);
            g.FillPath(brush, path);
        }

        // the line is drawn inside r
        public static void DrawRound(Graphics g, RectangleF r, float radius, Color color, float width)
        {
            float half = width / 2;
            var inner = new RectangleF(r.X + half, r.Y + half, r.Width - width, r.Height - width);
            using var path = RoundRect(inner, Math.Max(0, radius - half));
            using var pen = new Pen(color, width);
            g.DrawPath(pen, path);
        }

        // keyboard focus: a dark (light in dark mode) ring with a thin line in the window color inside, visible on every fill
        public static void DrawFocusRing(Graphics g, Rectangle bounds, float radius, Control c)
        {
            float outer = Px(c, 2f);
            DrawRound(g, bounds, radius, Colors.Focus, outer);
            var inner = RectangleF.Inflate(bounds, -outer, -outer);
            DrawRound(g, inner, Math.Max(0, radius - outer), Colors.Window, Px(c, 1f));
        }

        public static void DrawCheckBox(Graphics g, Rectangle box, bool isChecked, bool hover, bool enabled, Control c)
        {
            DrawCheckBox(g, box, isChecked ? CheckState.Checked : CheckState.Unchecked, hover, enabled, c);
        }

        // Indeterminate = some of what the box stands for is ticked: a dash instead of the tick
        public static void DrawCheckBox(Graphics g, Rectangle box, CheckState state, bool hover, bool enabled, Control c)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float radius = Px(c, 4f);
            if (state != CheckState.Unchecked)
            {
                Color fill = !enabled ? Colors.TextDisabled : hover ? Colors.AccentHover : Colors.Accent;
                FillRound(g, box, radius, fill);
                using var pen = new Pen(enabled ? Colors.OnAccent : Colors.Window, Px(c, 1.6f))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };
                if (state == CheckState.Indeterminate)
                {
                    float y = box.Y + box.Height * 0.5f;
                    g.DrawLine(pen, box.X + box.Width * 0.28f, y, box.X + box.Width * 0.72f, y);
                }
                else
                {
                    g.DrawLines(pen, new[]
                    {
                        new PointF(box.X + box.Width * 0.27f, box.Y + box.Height * 0.52f),
                        new PointF(box.X + box.Width * 0.43f, box.Y + box.Height * 0.68f),
                        new PointF(box.X + box.Width * 0.74f, box.Y + box.Height * 0.34f)
                    });
                }
            }
            else
            {
                FillRound(g, box, radius, hover && enabled ? Colors.ControlHover : Colors.Surface);
                DrawRound(g, box, radius, enabled ? Colors.FieldStroke : HighContrast ? Colors.TextDisabled : Colors.Line, Px(c, 1f));
            }
            g.SmoothingMode = old;
        }

        // ----- native calls (documented, a failure only changes the look) -----

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

        private sealed class MenuRenderer : ToolStripProfessionalRenderer
        {
            public MenuRenderer() : base(new MenuColors())
            {
                RoundedEdges = false;
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (!e.Item.Selected || !e.Item.Enabled) return; // the menu itself has the background color
                var old = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                float inset = Px(e.ToolStrip!, 4f);
                FillRound(e.Graphics, new RectangleF(inset, 0, e.Item.Width - 2 * inset, e.Item.Height), Px(e.ToolStrip!, 4f), Colors.ControlHover);
                e.Graphics.SmoothingMode = old;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? Colors.Text : Colors.TextDisabled;
                if (e.Item.IsOnDropDown && e.ToolStrip != null) e.TextRectangle = e.TextRectangle with { X = e.TextRectangle.X + Px(e.ToolStrip, 8) };
                base.OnRenderItemText(e);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using var pen = new Pen(Colors.ControlBorder);
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => Colors.Surface;
            public override Color ImageMarginGradientBegin => Colors.Surface;
            public override Color ImageMarginGradientMiddle => Colors.Surface;
            public override Color ImageMarginGradientEnd => Colors.Surface;
            public override Color MenuBorder => Colors.ControlBorder;
            public override Color MenuItemBorder => Colors.ControlHover;
            public override Color MenuItemSelected => Colors.ControlHover;
            public override Color SeparatorDark => Colors.Line;
            public override Color SeparatorLight => Colors.Surface;
        }
    }

    // Based on the Windows 11 colors. Contrast checked: text at least 4.5:1, field borders, focus and progress at least 3:1.
    internal sealed class Palette
    {
        public Color Window { get; init; }          // window background
        public Color Surface { get; init; }         // list, fields, menus
        public Color Line { get; init; }            // separators, borders of cards
        public Color Track { get; init; }           // empty part of a progress bar
        public Color Text { get; init; }
        public Color TextMuted { get; init; }
        public Color TextDisabled { get; init; }
        public Color Accent { get; init; }
        public Color AccentHover { get; init; }
        public Color AccentPressed { get; init; }
        public Color OnAccent { get; init; }        // text on the accent color
        public Color ControlFill { get; init; }     // buttons
        public Color ControlHover { get; init; }
        public Color ControlPressed { get; init; }
        public Color ControlText { get; init; }
        public Color ControlBorder { get; init; }
        public Color FieldStroke { get; init; }     // lower edge of fields, check box border
        public Color Focus { get; init; }
        public Color Selection { get; init; }       // selected row
        public Color SelectionText { get; init; }
        public Color RowHover { get; init; }
        public Color RowRunning { get; init; }      // song being downloaded
        public Color Ok { get; init; }
        public Color Error { get; init; }

        public static Palette LightColors => new()
        {
            Window = Hex(0xF3F3F3), Surface = Hex(0xFFFFFF), Line = Hex(0xE5E5E5), Track = Hex(0xE5E5E5),
            Text = Hex(0x1B1B1B), TextMuted = Hex(0x5F5F5F), TextDisabled = Hex(0xA0A0A0),
            Accent = Hex(0x005FB8), AccentHover = Hex(0x196EBF), AccentPressed = Hex(0x3380C6), OnAccent = Hex(0xFFFFFF),
            ControlFill = Hex(0xFFFFFF), ControlHover = Hex(0xF5F5F5), ControlPressed = Hex(0xEBEBEB),
            ControlText = Hex(0x1B1B1B), ControlBorder = Hex(0xD1D1D1), FieldStroke = Hex(0x8A8A8A),
            Focus = Hex(0x1B1B1B), Selection = Hex(0xE8F1FB), SelectionText = Hex(0x1B1B1B),
            RowHover = Hex(0xF5F5F5), RowRunning = Hex(0xF3F8FD),
            Ok = Hex(0x0F7B0F), Error = Hex(0xC42B1C)
        };

        public static Palette DarkColors => new()
        {
            Window = Hex(0x202020), Surface = Hex(0x2B2B2B), Line = Hex(0x3A3A3A), Track = Hex(0x3A3A3A),
            Text = Hex(0xFFFFFF), TextMuted = Hex(0xC5C5C5), TextDisabled = Hex(0x787878),
            Accent = Hex(0x60CDFF), AccentHover = Hex(0x5ABBE9), AccentPressed = Hex(0x53AAD2), OnAccent = Hex(0x000000),
            ControlFill = Hex(0x2D2D2D), ControlHover = Hex(0x383838), ControlPressed = Hex(0x262626),
            ControlText = Hex(0xFFFFFF), ControlBorder = Hex(0x4D4D4D), FieldStroke = Hex(0x9A9A9A),
            Focus = Hex(0xFFFFFF), Selection = Hex(0x2F4A63), SelectionText = Hex(0xFFFFFF),
            RowHover = Hex(0x323232), RowRunning = Hex(0x28343F),
            Ok = Hex(0x6CCB5F), Error = Hex(0xFF99A4)
        };

        // high contrast: only system colors, the words in the list carry the meaning
        public static Palette HighContrastColors() => new()
        {
            Window = SystemColors.Window, Surface = SystemColors.Window, Line = SystemColors.WindowText, Track = SystemColors.GrayText,
            Text = SystemColors.WindowText, TextMuted = SystemColors.WindowText, TextDisabled = SystemColors.GrayText,
            Accent = SystemColors.Highlight, AccentHover = SystemColors.Highlight, AccentPressed = SystemColors.Highlight,
            OnAccent = SystemColors.HighlightText,
            ControlFill = SystemColors.ButtonFace, ControlHover = SystemColors.ButtonFace, ControlPressed = SystemColors.ButtonFace,
            ControlText = SystemColors.ControlText, ControlBorder = SystemColors.ControlText, FieldStroke = SystemColors.WindowText,
            Focus = SystemColors.WindowText, Selection = SystemColors.Highlight, SelectionText = SystemColors.HighlightText,
            RowHover = SystemColors.Window, RowRunning = SystemColors.Window,
            Ok = SystemColors.WindowText, Error = SystemColors.WindowText
        };

        private static Color Hex(int rgb) => Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
    }
}
