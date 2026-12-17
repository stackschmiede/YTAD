using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;

namespace YTPD
{
    internal enum ButtonKind { Standard, Accent }

    // Flat button with rounded corners. Standard = neutral, Accent = the main action of a window.
    internal sealed class ThemedButton : Button
    {
        private ButtonKind kind = ButtonKind.Standard;
        private bool round;
        private bool hover;
        private bool pressed;

        public ThemedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        [DefaultValue(ButtonKind.Standard)]
        public ButtonKind Kind
        {
            get => kind;
            set { kind = value; Invalidate(); }
        }

        // a circle, for small buttons like "?"
        [DefaultValue(false)]
        public bool Round
        {
            get => round;
            set { round = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { pressed = true; Invalidate(); } base.OnKeyDown(e); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { pressed = false; Invalidate(); } base.OnKeyUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { pressed = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { hover = pressed = false; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnChangeUICues(UICuesEventArgs e) { Invalidate(); base.OnChangeUICues(e); }

        // ask once at the start: WinForms otherwise turns the focus display off for the whole window the first time
        // a control asks while the keyboard is already in use, and the first Tab shows no focus ring
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); _ = ShowFocusCues; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var c = Theme.Colors;
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? c.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill, border, text;
            if (!Enabled)
            {
                (fill, border, text) = (c.ControlFill, c.Line, c.TextDisabled);
            }
            else if (kind == ButtonKind.Accent)
            {
                fill = pressed ? c.AccentPressed : hover ? c.AccentHover : c.Accent;
                (border, text) = (fill, c.OnAccent);
            }
            else
            {
                fill = pressed ? c.ControlPressed : hover ? c.ControlHover : c.ControlFill;
                (border, text) = (c.ControlBorder, c.ControlText);
            }

            var bounds = ClientRectangle;
            float radius = round ? Math.Min(bounds.Width, bounds.Height) / 2f : Theme.Px(this, 4f);
            Theme.FillRound(g, bounds, radius, fill);
            Theme.DrawRound(g, bounds, radius, border, Theme.Px(this, 1f));
            TextRenderer.DrawText(g, Text, Font, bounds, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues) Theme.DrawFocusRing(g, bounds, radius, this);
        }
    }

    // Check box with a rounded box, checked = accent color
    internal sealed class ThemedCheckBox : CheckBox
    {
        private bool hover;

        public ThemedCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
        protected override void OnCheckStateChanged(EventArgs e) { Invalidate(); base.OnCheckStateChanged(e); } // ticked <-> partly ticked
        protected override void OnChangeUICues(UICuesEventArgs e) { Invalidate(); base.OnChangeUICues(e); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); _ = ShowFocusCues; } // see ThemedButton

        protected override void OnPaint(PaintEventArgs e)
        {
            var c = Theme.Colors;
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? c.Window);

            int size = Theme.Px(this, 20);
            int left = Theme.Px(this, 6);
            var box = new Rectangle(left, (Height - size) / 2, size, size);
            Theme.DrawCheckBox(g, box, CheckState, hover, Enabled, this);

            var textBounds = new Rectangle(box.Right + Theme.Px(this, 8), 0, Math.Max(0, Width - box.Right - Theme.Px(this, 8)), Height);
            TextRenderer.DrawText(g, Text, Font, textBounds, Enabled ? c.Text : c.TextDisabled,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (Focused && ShowFocusCues)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Theme.DrawFocusRing(g, ClientRectangle, Theme.Px(this, 4f), this);
            }
        }
    }

    // Text field: a borderless TextBox inside a drawn, rounded frame.
    // Passes on what the app uses (Text, TextChanged, Clear, ReadOnly, PlaceholderText, AccessibleName).
    [DefaultEvent(nameof(TextChanged))]
    internal sealed class ThemedTextBox : Control
    {
        private readonly HintTextBox box = new();

        public ThemedTextBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false); // tab and focus go to the inner TextBox
            TabStop = false;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Theme.Colors.Surface;
            box.ForeColor = Theme.Colors.Text;
            box.TextChanged += (_, e) => OnTextChanged(e);
            box.GotFocus += (_, _) => Invalidate();
            box.LostFocus += (_, _) => Invalidate();
            Controls.Add(box);
        }

        [AllowNull]
        public override string Text
        {
            get => box.Text;
            set => box.Text = value;
        }

        [DefaultValue(false)]
        public bool ReadOnly
        {
            get => box.ReadOnly;
            set { box.ReadOnly = value; box.BackColor = Theme.Colors.Surface; Invalidate(); }
        }

        [DefaultValue("")]
        [AllowNull]
        public string PlaceholderText
        {
            get => box.Hint;
            set { box.Hint = value ?? ""; box.Invalidate(); }
        }

        // the inner TextBox is what screen readers see
        [DefaultValue("")]
        [AllowNull]
        public new string AccessibleName
        {
            get => box.AccessibleName ?? "";
            set { box.AccessibleName = value; base.AccessibleName = value; }
        }

        public void Clear() => box.Clear();

        protected override void OnMouseDown(MouseEventArgs e)
        {
            box.Focus();
            base.OnMouseDown(e);
        }

        // the inner box is placed here, in pixels for the current scaling: the automatic scaling must not move it again
        protected override bool ScaleChildren => false;

        private void PlaceBox()
        {
            int pad = Theme.Px(this, 10);
            box.SetBounds(pad, (Height - box.Height) / 2, Math.Max(0, Width - 2 * pad), box.Height);
        }

        protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); PlaceBox(); }
        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); PlaceBox(); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); PlaceBox(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); PlaceBox(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var c = Theme.Colors;
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? c.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var bounds = ClientRectangle;
            float radius = Theme.Px(this, 4f);
            bool focused = box.Focused;
            Theme.FillRound(g, bounds, radius, c.Surface);
            Theme.DrawRound(g, bounds, radius, focused ? c.Accent : c.ControlBorder, Theme.Px(this, 1f));

            // lower edge: strong for editable fields, accent and thicker with focus (like Windows 11)
            float edge = Theme.Px(this, focused ? 2f : 1f);
            Color edgeColor = focused ? c.Accent : box.ReadOnly ? c.ControlBorder : c.FieldStroke;
            g.SmoothingMode = SmoothingMode.None;
            using (var clip = Theme.RoundRect(bounds, radius))
            {
                g.SetClip(clip);
                using var brush = new SolidBrush(edgeColor);
                g.FillRectangle(brush, 0, Height - edge, Width, edge);
                g.ResetClip();
            }
        }

        // TextBox with an own placeholder: the built-in one uses a fixed gray that is too faint on dark backgrounds
        private sealed class HintTextBox : TextBox
        {
            private const int WM_PAINT = 0x000F;
            [DefaultValue("")]
            public string Hint { get; set; } = "";

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg != WM_PAINT || TextLength > 0 || Hint.Length == 0) return;
                using var g = CreateGraphics();
                TextRenderer.DrawText(g, Hint, Font, new Rectangle(1, 0, ClientSize.Width - 1, ClientSize.Height), Theme.Colors.TextMuted, BackColor,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }
    }

    // Card with rounded corners around a list
    internal sealed class CardPanel : Panel
    {
        private bool highlight;

        // a frame in the accent color: something can be dropped here
        [DefaultValue(false)]
        public bool Highlight
        {
            get => highlight;
            set { highlight = value; Invalidate(); }
        }

        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Padding = new Padding(Theme.Px(this, 4)); // keeps the content inside the rounded corners
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var c = Theme.Colors;
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? c.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float radius = Theme.Px(this, 8f);
            Theme.FillRound(g, ClientRectangle, radius, c.Surface);
            Theme.DrawRound(g, ClientRectangle, radius, highlight ? c.Accent : c.Line, Theme.Px(this, highlight ? 2f : 1f));
        }
    }

    // Thin progress bar in the theme colors, like the bars in the list. It is still a ProgressBar, so screen readers
    // and UI Automation read its value. Running = how long it takes isn't known: a short piece moves from left to right.
    internal sealed class ThemedProgressBar : ProgressBar
    {
        private const float Piece = 0.3f; // length of the moving piece, part of the width
        private readonly System.Windows.Forms.Timer runner = new() { Interval = 30 };
        private bool running;
        private float offset; // left edge of the moving piece, from -Piece to 1

        public ThemedProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            runner.Tick += (_, _) => { offset = offset >= 1f ? -Piece : offset + 0.015f; Invalidate(); };
        }

        [DefaultValue(false)]
        public bool Running
        {
            get => running;
            set { running = value; offset = -Piece; UpdateRunner(); Invalidate(); }
        }

        // shows "done of total", for work in known steps
        public void ShowSteps(int done, int total)
        {
            Running = false;
            Maximum = Math.Max(1, total);
            Value = Math.Clamp(done, 0, Maximum);
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e) { UpdateRunner(); base.OnVisibleChanged(e); }

        // the timer only ticks while the piece is visible and moving
        private void UpdateRunner() => runner.Enabled = running && Visible;

        protected override void Dispose(bool disposing)
        {
            if (disposing) runner.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var c = Theme.Colors;
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? c.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var bar = ClientRectangle;
            float radius = bar.Height / 2f;
            Theme.FillRound(g, bar, radius, c.Track);
            RectangleF fill;
            if (running)
            {
                float left = Math.Max(0f, offset) * bar.Width;
                float right = Math.Min(1f, offset + Piece) * bar.Width;
                fill = new RectangleF(bar.X + left, bar.Y, right - left, bar.Height);
            }
            else
            {
                float part = Maximum > Minimum ? (float)(Value - Minimum) / (Maximum - Minimum) : 0f;
                fill = new RectangleF(bar.X, bar.Y, part * bar.Width, bar.Height);
            }
            if (fill.Width >= 1f) Theme.FillRound(g, fill, Math.Min(radius, fill.Width / 2f), c.Accent);
        }
    }

    // List without row headers and vertical lines: whole rows, hover, own focus frame, dark scroll bars.
    // Check box columns are drawn like ThemedCheckBox.
    internal sealed class ThemedGrid : DataGridView
    {
        private int hoverRow = -1;
        private int focusRow = -1;

        public ThemedGrid()
        {
            var c = Theme.Colors;
            DoubleBuffered = true;
            BorderStyle = BorderStyle.None;
            BackgroundColor = c.Surface;
            GridColor = c.Line;
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            EnableHeadersVisualStyles = false;
            RowHeadersVisible = false;
            SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            AllowUserToResizeRows = false;
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            StandardTab = true; // Tab leaves the list, the arrow keys move inside

            DefaultCellStyle.BackColor = c.Surface;
            DefaultCellStyle.ForeColor = c.Text;
            DefaultCellStyle.SelectionBackColor = c.Selection;
            DefaultCellStyle.SelectionForeColor = c.SelectionText;
            DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            ColumnHeadersDefaultCellStyle.BackColor = c.Surface;
            ColumnHeadersDefaultCellStyle.ForeColor = c.Text;
            ColumnHeadersDefaultCellStyle.SelectionBackColor = c.Surface;
            ColumnHeadersDefaultCellStyle.SelectionForeColor = c.Text;
            ColumnHeadersDefaultCellStyle.Font = Theme.Strong;
            ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        }

        // shown in the middle of the list while it is empty
        [DefaultValue("")]
        public string EmptyText { get; set; } = "";

        [Browsable(false)]
        public int HoverRow => hoverRow;

        // false for a row whose check box can't be ticked: it is drawn grayed out
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Predicate<int>? CheckEnabled { get; set; }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // pixel sizes after the window scaling, they don't grow with it by themselves
            RowTemplate.Height = Theme.Px(this, 30);
            foreach (DataGridViewRow row in Rows) row.Height = RowTemplate.Height; // rows added before the window was shown
            ColumnHeadersHeight = Theme.Px(this, 32);
            var pad = new Padding(Theme.Px(this, 8), 0, Theme.Px(this, 8), 0);
            DefaultCellStyle.Padding = pad;
            ColumnHeadersDefaultCellStyle.Padding = pad;
            foreach (Control child in Controls)
            {
                if (child is not ScrollBar) continue;
                child.HandleCreated += (_, _) => Theme.SetDarkScrollBars(child);
                if (child.IsHandleCreated) Theme.SetDarkScrollBars(child);
            }
            _ = ShowFocusCues; // see ThemedButton
        }

        protected override void OnCellMouseEnter(DataGridViewCellEventArgs e)
        {
            SetHoverRow(e.RowIndex);
            base.OnCellMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            SetHoverRow(-1);
            base.OnMouseLeave(e);
        }

        private void SetHoverRow(int row)
        {
            if (row == hoverRow) return;
            int old = hoverRow;
            hoverRow = row;
            RefreshRow(old);
            RefreshRow(row);
        }

        private void RefreshRow(int row)
        {
            if (row >= 0 && row < Rows.Count) InvalidateRow(row);
        }

        protected override void OnCellFormatting(DataGridViewCellFormattingEventArgs e)
        {
            base.OnCellFormatting(e); // the window may color the row first, hover wins
            if (e.RowIndex >= 0 && e.RowIndex == hoverRow && e.CellStyle != null) e.CellStyle.BackColor = Theme.Colors.RowHover;
        }

        protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e)
        {
            var g = e.Graphics;
            if (g == null || e.CellStyle == null)
            {
                base.OnCellPainting(e);
                return;
            }

            if (e.RowIndex == -1 && e.ColumnIndex >= 0)
            {
                // header: flat, with a line below
                e.PaintBackground(e.CellBounds, false);
                e.PaintContent(e.CellBounds);
                using var pen = new Pen(Theme.Colors.Line);
                g.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                e.Handled = true;
                return;
            }

            base.OnCellPainting(e); // the window draws its own cells (progress, status)
            if (e.Handled || e.RowIndex < 0) return;

            if (e.ColumnIndex >= 0 && Columns[e.ColumnIndex] is DataGridViewCheckBoxColumn)
            {
                e.Paint(e.ClipBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border | DataGridViewPaintParts.SelectionBackground);
                if (!Rows[e.RowIndex].IsNewRow)
                {
                    int size = Theme.Px(this, 20);
                    var box = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - size) / 2, e.CellBounds.Y + (e.CellBounds.Height - size) / 2, size, size);
                    CheckState state = e.FormattedValue switch { CheckState s => s, true => CheckState.Checked, _ => CheckState.Unchecked };
                    Theme.DrawCheckBox(g, box, state, false, CheckEnabled?.Invoke(e.RowIndex) ?? true, this);
                }
                e.Handled = true;
                return;
            }

            // everything else as usual, but without the dotted focus frame around the cell
            e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.Focus);
            e.Handled = true;
        }

        // keyboard focus: a frame around the whole current row
        protected override void OnRowPostPaint(DataGridViewRowPostPaintEventArgs e)
        {
            base.OnRowPostPaint(e);
            if (!Focused || !ShowFocusCues || e.RowIndex != CurrentCellAddress.Y) return;
            var g = e.Graphics;
            if (g == null) return;
            var bounds = e.RowBounds;
            bounds.Width = Math.Min(bounds.Width, Columns.GetColumnsWidth(DataGridViewElementStates.Visible) - HorizontalScrollingOffset);
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.DrawRound(g, bounds, Theme.Px(this, 4f), Theme.Colors.Focus, Theme.Px(this, 2f));
            g.SmoothingMode = old;
        }

        protected override void OnCurrentCellChanged(EventArgs e)
        {
            base.OnCurrentCellChanged(e);
            RefreshRow(focusRow);
            focusRow = CurrentCellAddress.Y;
            RefreshRow(focusRow);
        }

        protected override void OnEnter(EventArgs e) { base.OnEnter(e); RefreshRow(CurrentCellAddress.Y); }
        protected override void OnChangeUICues(UICuesEventArgs e) { base.OnChangeUICues(e); RefreshRow(CurrentCellAddress.Y); }
        protected override void OnLeave(EventArgs e) { base.OnLeave(e); RefreshRow(CurrentCellAddress.Y); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (EmptyText.Length == 0 || Rows.Count > (AllowUserToAddRows ? 1 : 0)) return;
            int top = ColumnHeadersVisible ? ColumnHeadersHeight : 0;
            if (AllowUserToAddRows) top += RowTemplate.Height;
            var area = new Rectangle(Theme.Px(this, 24), top, Math.Max(0, ClientSize.Width - Theme.Px(this, 48)), Math.Max(0, ClientSize.Height - top));
            TextRenderer.DrawText(e.Graphics, EmptyText, Font, area, Theme.Colors.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
    }
}
