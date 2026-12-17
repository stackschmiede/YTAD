namespace YTPD.Properties
{
    partial class frmImport
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            lbl_Title = new Label();
            lbl_Hint = new Label();
            chk_All = new ThemedCheckBox();
            bar_search = new ThemedProgressBar();
            card_songs = new CardPanel();
            grid = new ThemedGrid();
            col_Add = new DataGridViewCheckBoxColumn();
            col_Song = new DataGridViewTextBoxColumn();
            col_Artist = new DataGridViewTextBoxColumn();
            col_Length = new DataGridViewTextBoxColumn();
            col_Status = new DataGridViewTextBoxColumn();
            col_Found = new DataGridViewTextBoxColumn();
            col_Off = new DataGridViewTextBoxColumn();
            btn_Listen = new ThemedButton();
            txt_Link = new ThemedTextBox();
            btn_UseLink = new ThemedButton();
            lbl_Selected = new Label();
            btn_Cancel = new ThemedButton();
            btn_AddToList = new ThemedButton();
            card_songs.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
            SuspendLayout();
            //
            // lbl_Title
            //
            lbl_Title.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lbl_Title.AutoEllipsis = true;
            lbl_Title.Location = new Point(16, 10);
            lbl_Title.Name = "lbl_Title";
            lbl_Title.Size = new Size(1048, 30);
            lbl_Title.TabIndex = 0;
            lbl_Title.Text = "Song list";
            lbl_Title.TextAlign = ContentAlignment.MiddleLeft;
            lbl_Title.UseMnemonic = false;
            //
            // lbl_Hint
            //
            lbl_Hint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lbl_Hint.AutoEllipsis = true;
            lbl_Hint.Location = new Point(16, 40);
            lbl_Hint.Name = "lbl_Hint";
            lbl_Hint.Size = new Size(1048, 22);
            lbl_Hint.TabIndex = 1;
            lbl_Hint.TextAlign = ContentAlignment.MiddleLeft;
            //
            // chk_All
            //
            chk_All.AutoCheck = false;
            chk_All.Enabled = false;
            chk_All.Location = new Point(16, 68);
            chk_All.Name = "chk_All";
            chk_All.Size = new Size(380, 28);
            chk_All.TabIndex = 2;
            chk_All.Text = "All songs";
            chk_All.ThreeState = true;
            chk_All.Click += chk_All_Click;
            //
            // bar_search
            //
            bar_search.AccessibleName = "Looking for the songs";
            bar_search.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            bar_search.Location = new Point(16, 96);
            bar_search.Name = "bar_search";
            bar_search.Size = new Size(1048, 3);
            //
            // card_songs
            //
            card_songs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            card_songs.Controls.Add(grid);
            card_songs.Location = new Point(16, 100);
            card_songs.Name = "card_songs";
            card_songs.Size = new Size(1048, 392);
            card_songs.TabIndex = 3;
            //
            // grid
            //
            grid.AccessibleName = "Songs";
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.Columns.AddRange(new DataGridViewColumn[] { col_Add, col_Song, col_Artist, col_Length, col_Status, col_Found, col_Off });
            grid.Dock = DockStyle.Fill;
            grid.Location = new Point(0, 0);
            grid.MultiSelect = false;
            grid.Name = "grid";
            grid.ReadOnly = true;
            grid.Size = new Size(1048, 392);
            grid.TabIndex = 0;
            //
            // col_Add
            //
            col_Add.HeaderText = "Add";
            col_Add.Name = "col_Add";
            col_Add.ThreeState = true;
            col_Add.Width = 52;
            //
            // col_Song
            //
            col_Song.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            col_Song.FillWeight = 40F;
            col_Song.HeaderText = "Song";
            col_Song.Name = "col_Song";
            col_Song.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // col_Artist
            //
            col_Artist.HeaderText = "Artist";
            col_Artist.Name = "col_Artist";
            col_Artist.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Artist.Width = 150;
            //
            // col_Length
            //
            col_Length.HeaderText = "Length";
            col_Length.Name = "col_Length";
            col_Length.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Length.Width = 72;
            //
            // col_Status
            //
            col_Status.HeaderText = "Status";
            col_Status.Name = "col_Status";
            col_Status.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Status.Width = 150;
            //
            // col_Found
            //
            col_Found.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            col_Found.FillWeight = 60F;
            col_Found.HeaderText = "On YouTube Music";
            col_Found.Name = "col_Found";
            col_Found.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // col_Off
            //
            col_Off.HeaderText = "Off by";
            col_Off.Name = "col_Off";
            col_Off.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Off.Width = 72;
            //
            // btn_Listen
            //
            btn_Listen.AccessibleName = "Listen to the selected song in the browser";
            btn_Listen.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btn_Listen.Enabled = false;
            btn_Listen.Location = new Point(16, 502);
            btn_Listen.Name = "btn_Listen";
            btn_Listen.Size = new Size(100, 28);
            btn_Listen.TabIndex = 4;
            btn_Listen.Text = "Listen";
            btn_Listen.Click += btn_Listen_Click;
            //
            // txt_Link
            //
            txt_Link.AccessibleName = "Another link for the selected song";
            txt_Link.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txt_Link.Location = new Point(128, 502);
            txt_Link.Name = "txt_Link";
            txt_Link.PlaceholderText = "Not the right one? Paste another YouTube link for the selected song";
            txt_Link.Size = new Size(824, 28);
            txt_Link.TabIndex = 5;
            //
            // btn_UseLink
            //
            btn_UseLink.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_UseLink.Enabled = false;
            btn_UseLink.Location = new Point(964, 502);
            btn_UseLink.Name = "btn_UseLink";
            btn_UseLink.Size = new Size(100, 28);
            btn_UseLink.TabIndex = 6;
            btn_UseLink.Text = "Use link";
            btn_UseLink.Click += btn_UseLink_Click;
            //
            // lbl_Selected
            //
            lbl_Selected.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lbl_Selected.AutoEllipsis = true;
            lbl_Selected.Location = new Point(16, 548);
            lbl_Selected.Name = "lbl_Selected";
            lbl_Selected.Size = new Size(820, 32);
            lbl_Selected.TabIndex = 7;
            lbl_Selected.TextAlign = ContentAlignment.MiddleLeft;
            //
            // btn_Cancel
            //
            btn_Cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_Cancel.DialogResult = DialogResult.Cancel;
            btn_Cancel.Location = new Point(852, 548);
            btn_Cancel.Name = "btn_Cancel";
            btn_Cancel.Size = new Size(100, 32);
            btn_Cancel.TabIndex = 8;
            btn_Cancel.Text = "Cancel";
            //
            // btn_AddToList
            //
            btn_AddToList.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_AddToList.Enabled = false;
            btn_AddToList.Kind = ButtonKind.Accent;
            btn_AddToList.Location = new Point(964, 548);
            btn_AddToList.Name = "btn_AddToList";
            btn_AddToList.Size = new Size(100, 32);
            btn_AddToList.TabIndex = 9;
            btn_AddToList.Text = "Add to list";
            btn_AddToList.Click += btn_AddToList_Click;
            //
            // frmImport
            //
            AcceptButton = btn_AddToList;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = btn_Cancel;
            ClientSize = new Size(1080, 596);
            Controls.Add(btn_AddToList);
            Controls.Add(btn_Cancel);
            Controls.Add(lbl_Selected);
            Controls.Add(btn_UseLink);
            Controls.Add(txt_Link);
            Controls.Add(btn_Listen);
            Controls.Add(card_songs);
            Controls.Add(bar_search);
            Controls.Add(chk_All);
            Controls.Add(lbl_Hint);
            Controls.Add(lbl_Title);
            MinimizeBox = false;
            Name = "frmImport";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Add songs from a list";
            card_songs.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)grid).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Label lbl_Title;
        private Label lbl_Hint;
        private ThemedCheckBox chk_All;
        private ThemedProgressBar bar_search;
        private CardPanel card_songs;
        private ThemedGrid grid;
        private DataGridViewCheckBoxColumn col_Add;
        private DataGridViewTextBoxColumn col_Song;
        private DataGridViewTextBoxColumn col_Artist;
        private DataGridViewTextBoxColumn col_Length;
        private DataGridViewTextBoxColumn col_Status;
        private DataGridViewTextBoxColumn col_Found;
        private DataGridViewTextBoxColumn col_Off;
        private ThemedButton btn_Listen;
        private ThemedTextBox txt_Link;
        private ThemedButton btn_UseLink;
        private Label lbl_Selected;
        private ThemedButton btn_Cancel;
        private ThemedButton btn_AddToList;
    }
}
