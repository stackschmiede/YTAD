namespace YTPD
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            label1 = new Label();
            txt_URL = new ThemedTextBox();
            btn_GetAlbum = new ThemedButton();
            bar_adding = new ThemedProgressBar();
            card_downloads = new CardPanel();
            dgv_downloads = new ThemedGrid();
            Artist = new DataGridViewTextBoxColumn();
            Album = new DataGridViewTextBoxColumn();
            SongNum = new DataGridViewTextBoxColumn();
            Song = new DataGridViewTextBoxColumn();
            Duration = new DataGridViewTextBoxColumn();
            Link = new DataGridViewTextBoxColumn();
            DL = new DataGridViewTextBoxColumn();
            Tagged = new DataGridViewTextBoxColumn();
            Converted = new DataGridViewTextBoxColumn();
            label2 = new Label();
            txt_Dir = new ThemedTextBox();
            button2 = new ThemedButton();
            timer1 = new System.Windows.Forms.Timer(components);
            timer_tag = new System.Windows.Forms.Timer(components);
            timer_convert = new System.Windows.Forms.Timer(components);
            btn_Pause = new ThemedButton();
            btn_Resume = new ThemedButton();
            btn_ClearFinished = new ThemedButton();
            contextMenuStrip1 = new ContextMenuStrip(components);
            menu_cleardata = new ToolStripMenuItem();
            openDataFileToolStripMenuItem = new ToolStripMenuItem();
            saveTableToolStripMenuItem = new ToolStripMenuItem();
            toolStripSeparator1 = new ToolStripSeparator();
            correctArtistToolStripMenuItem = new ToolStripMenuItem();
            correctAlbumToolStripMenuItem = new ToolStripMenuItem();
            correctSongToolStripMenuItem = new ToolStripMenuItem();
            removeSongToolMenuItem1 = new ToolStripMenuItem();
            toolStripSeparator2 = new ToolStripSeparator();
            RestartBadItems = new ToolStripMenuItem();
            lbl_status = new Label();
            timer_count = new System.Windows.Forms.Timer(components);
            btn_GetArtist = new ThemedButton();
            webView21 = new Microsoft.Web.WebView2.WinForms.WebView2();
            txt_Cookies = new ThemedTextBox();
            label3 = new Label();
            button1 = new ThemedButton();
            chk_Cookies = new ThemedCheckBox();
            btn_CookieHelp = new ThemedButton();
            btn_ForgetCookies = new ThemedButton();
            btn_URLHelp = new ThemedButton();
            card_downloads.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgv_downloads).BeginInit();
            contextMenuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)webView21).BeginInit();
            SuspendLayout();
            //
            // label1
            //
            label1.Location = new Point(12, 12);
            label1.Name = "label1";
            label1.Size = new Size(56, 28);
            label1.TabIndex = 0;
            label1.Text = "URL";
            label1.TextAlign = ContentAlignment.MiddleLeft;
            //
            // txt_URL
            //
            txt_URL.AccessibleName = "URL";
            txt_URL.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_URL.Location = new Point(76, 12);
            txt_URL.Name = "txt_URL";
            txt_URL.PlaceholderText = "Paste a YouTube Music album or artist URL";
            txt_URL.Size = new Size(522, 28);
            txt_URL.TabIndex = 1;
            txt_URL.TextChanged += txt_URL_TextChanged;
            //
            // btn_GetAlbum
            //
            btn_GetAlbum.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_GetAlbum.Kind = ButtonKind.Accent;
            btn_GetAlbum.Location = new Point(604,12);
            btn_GetAlbum.Name = "btn_GetAlbum";
            btn_GetAlbum.Size = new Size(112, 28);
            btn_GetAlbum.TabIndex = 2;
            btn_GetAlbum.Text = "+ Album";
            btn_GetAlbum.Click += button1_Click;
            //
            // btn_GetArtist
            //
            btn_GetArtist.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_GetArtist.Location = new Point(722,12);
            btn_GetArtist.Name = "btn_GetArtist";
            btn_GetArtist.Size = new Size(112, 28);
            btn_GetArtist.TabIndex = 3;
            btn_GetArtist.Text = "+ Artist";
            btn_GetArtist.Click += button3_Click_2;
            //
            // btn_URLHelp
            //
            btn_URLHelp.AccessibleName = "Help: URL";
            btn_URLHelp.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_URLHelp.Location = new Point(840, 12);
            btn_URLHelp.Name = "btn_URLHelp";
            btn_URLHelp.Round = true;
            btn_URLHelp.Size = new Size(28, 28);
            btn_URLHelp.TabIndex = 4;
            btn_URLHelp.Text = "?";
            btn_URLHelp.Click += label4_Click;
            //
            // bar_adding
            //
            bar_adding.AccessibleName = "Adding songs";
            bar_adding.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            bar_adding.Location = new Point(76, 42);
            bar_adding.Name = "bar_adding";
            bar_adding.Size = new Size(792, 3);
            bar_adding.Visible = false;
            //
            // label2
            //
            label2.Location = new Point(12, 46);
            label2.Name = "label2";
            label2.Size = new Size(56, 28);
            label2.TabIndex = 5;
            label2.Text = "Folder";
            label2.TextAlign = ContentAlignment.MiddleLeft;
            //
            // txt_Dir
            //
            txt_Dir.AccessibleName = "Download folder";
            txt_Dir.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_Dir.Location = new Point(76, 46);
            txt_Dir.Name = "txt_Dir";
            txt_Dir.PlaceholderText = "Choose a download folder";
            txt_Dir.ReadOnly = true;
            txt_Dir.Size = new Size(522, 28);
            txt_Dir.TabIndex = 6;
            //
            // button2
            //
            button2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            button2.Location = new Point(604,46);
            button2.Name = "button2";
            button2.Size = new Size(112, 28);
            button2.TabIndex = 7;
            button2.Text = "Browse";
            button2.Click += button2_Click;
            //
            // label3
            //
            label3.Location = new Point(12, 80);
            label3.Name = "label3";
            label3.Size = new Size(56, 28);
            label3.TabIndex = 8;
            label3.Text = "Cookies";
            label3.TextAlign = ContentAlignment.MiddleLeft;
            //
            // txt_Cookies
            //
            txt_Cookies.AccessibleName = "Cookie file";
            txt_Cookies.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_Cookies.Location = new Point(76, 80);
            txt_Cookies.Name = "txt_Cookies";
            txt_Cookies.PlaceholderText = "No cookie file selected";
            txt_Cookies.ReadOnly = true;
            txt_Cookies.Size = new Size(488, 28);
            txt_Cookies.TabIndex = 9;
            //
            // btn_ForgetCookies
            //
            btn_ForgetCookies.AccessibleName = "Forget cookie file";
            btn_ForgetCookies.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_ForgetCookies.Location = new Point(570, 80);
            btn_ForgetCookies.Name = "btn_ForgetCookies";
            btn_ForgetCookies.Round = true;
            btn_ForgetCookies.Size = new Size(28, 28);
            btn_ForgetCookies.TabIndex = 10;
            btn_ForgetCookies.Text = "×";
            btn_ForgetCookies.Visible = false;
            //
            // button1
            //
            button1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            button1.Location = new Point(604,80);
            button1.Name = "button1";
            button1.Size = new Size(112, 28);
            button1.TabIndex = 11;
            button1.Text = "Browse";
            button1.Click += button1_Click_1;
            //
            // chk_Cookies
            //
            chk_Cookies.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            chk_Cookies.Location = new Point(722,80);
            chk_Cookies.Name = "chk_Cookies";
            chk_Cookies.Size = new Size(112, 28);
            chk_Cookies.TabIndex = 12;
            chk_Cookies.Text = "Use Cookies";
            chk_Cookies.CheckedChanged += chk_Cookies_CheckedChanged;
            //
            // btn_CookieHelp
            //
            btn_CookieHelp.AccessibleName = "Help: cookies";
            btn_CookieHelp.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_CookieHelp.Location = new Point(840, 80);
            btn_CookieHelp.Name = "btn_CookieHelp";
            btn_CookieHelp.Round = true;
            btn_CookieHelp.Size = new Size(28, 28);
            btn_CookieHelp.TabIndex = 13;
            btn_CookieHelp.Text = "?";
            btn_CookieHelp.Click += lbl_CookieHelp_Click;
            //
            // card_downloads
            //
            card_downloads.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            card_downloads.Controls.Add(dgv_downloads);
            card_downloads.Location = new Point(12, 118);
            card_downloads.Name = "card_downloads";
            card_downloads.Size = new Size(856, 352);
            card_downloads.TabIndex = 14;
            //
            // dgv_downloads
            //
            dgv_downloads.AccessibleName = "Downloads";
            dgv_downloads.Columns.AddRange(new DataGridViewColumn[] { Artist, Album, SongNum, Song, Duration, Link, DL, Tagged, Converted });
            dgv_downloads.Dock = DockStyle.Fill;
            dgv_downloads.EmptyText = "No songs yet. Paste a YouTube Music album or artist URL above, then click \"+ Album\" or \"+ Artist\".";
            dgv_downloads.Location = new Point(0, 0);
            dgv_downloads.Name = "dgv_downloads";
            dgv_downloads.Size = new Size(856, 352);
            dgv_downloads.TabIndex = 0;
            dgv_downloads.CellClick += dgv_downloads_CellClick;
            dgv_downloads.CellDoubleClick += dgv_downloads_CellDoubleClick;
            dgv_downloads.MouseDown += dgv_downloads_MouseDown;
            //
            // Artist
            //
            Artist.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            Artist.FillWeight = 150F;
            Artist.HeaderText = "Artist";
            Artist.Name = "Artist";
            Artist.Width = 150;
            //
            // Album
            //
            Album.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            Album.FillWeight = 150F;
            Album.HeaderText = "Album";
            Album.Name = "Album";
            Album.Width = 150;
            //
            // SongNum
            //
            SongNum.HeaderText = "#";
            SongNum.Name = "SongNum";
            SongNum.AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
            //
            // Song
            //
            Song.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            Song.FillWeight = 200F;
            Song.HeaderText = "Song";
            Song.Name = "Song";
            Song.Width = 200;
            //
            // Duration
            //
            Duration.HeaderText = "Duration";
            Duration.Name = "Duration";
            Duration.AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
            //
            // Link
            //
            Link.HeaderText = "Link";
            Link.Name = "Link";
            Link.Visible = false;
            //
            // DL
            //
            DL.HeaderText = "DL %";
            DL.Name = "DL";
            DL.Width = 140;
            //
            // Tagged
            //
            Tagged.HeaderText = "Tagged";
            Tagged.Name = "Tagged";
            Tagged.Visible = false;
            //
            // Converted
            //
            Converted.HeaderText = "Status";
            Converted.Name = "Converted";
            Converted.ReadOnly = true;
            Converted.Width = 130;
            //
            // timer1
            //
            timer1.Interval = 1000;
            timer1.Tick += timer1_Tick;
            //
            // timer_tag
            //
            timer_tag.Interval = 10000;
            timer_tag.Tick += timer_tag_Tick;
            //
            // timer_convert
            //
            timer_convert.Interval = 30000;
            timer_convert.Tick += timer_convert_Tick;
            //
            // btn_Pause
            //
            btn_Pause.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_Pause.Location = new Point(764, 480);
            btn_Pause.Name = "btn_Pause";
            btn_Pause.Size = new Size(104, 28);
            btn_Pause.TabIndex = 16;
            btn_Pause.Text = "Pause";
            btn_Pause.Visible = false;
            btn_Pause.Click += btn_Pause_Click;
            //
            // btn_Resume
            //
            btn_Resume.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_Resume.Kind = ButtonKind.Accent;
            btn_Resume.Location = new Point(764, 480);
            btn_Resume.Name = "btn_Resume";
            btn_Resume.Size = new Size(104, 28);
            btn_Resume.TabIndex = 17;
            btn_Resume.Text = "Start";
            btn_Resume.Click += btn_Resume_Click;
            //
            // btn_ClearFinished
            //
            btn_ClearFinished.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_ClearFinished.Location = new Point(646, 480);
            btn_ClearFinished.Name = "btn_ClearFinished";
            btn_ClearFinished.Size = new Size(112, 28);
            btn_ClearFinished.TabIndex = 15;
            btn_ClearFinished.Text = "Clear finished";
            //
            // contextMenuStrip1
            //
            contextMenuStrip1.Items.AddRange(new ToolStripItem[] { menu_cleardata, openDataFileToolStripMenuItem, saveTableToolStripMenuItem, toolStripSeparator1, correctArtistToolStripMenuItem, correctAlbumToolStripMenuItem, correctSongToolStripMenuItem, removeSongToolMenuItem1, toolStripSeparator2, RestartBadItems });
            contextMenuStrip1.Name = "contextMenuStrip1";
            contextMenuStrip1.Size = new Size(213, 192);
            //
            // menu_cleardata
            //
            menu_cleardata.Name = "menu_cleardata";
            menu_cleardata.Size = new Size(212, 22);
            menu_cleardata.Text = "Clear Data";
            menu_cleardata.Click += menu_cleardata_Click;
            //
            // openDataFileToolStripMenuItem
            //
            openDataFileToolStripMenuItem.Name = "openDataFileToolStripMenuItem";
            openDataFileToolStripMenuItem.Size = new Size(212, 22);
            openDataFileToolStripMenuItem.Text = "Open Data Folder";
            openDataFileToolStripMenuItem.Click += openDataFileToolStripMenuItem_Click;
            //
            // saveTableToolStripMenuItem
            //
            saveTableToolStripMenuItem.Name = "saveTableToolStripMenuItem";
            saveTableToolStripMenuItem.Size = new Size(212, 22);
            saveTableToolStripMenuItem.Text = "Save Table";
            saveTableToolStripMenuItem.Click += saveTableToolStripMenuItem_Click;
            //
            // toolStripSeparator1
            //
            toolStripSeparator1.Name = "toolStripSeparator1";
            toolStripSeparator1.Size = new Size(209, 6);
            //
            // correctArtistToolStripMenuItem
            //
            correctArtistToolStripMenuItem.Name = "correctArtistToolStripMenuItem";
            correctArtistToolStripMenuItem.Size = new Size(212, 22);
            correctArtistToolStripMenuItem.Text = "Correct Artist";
            correctArtistToolStripMenuItem.Click += correctArtistToolStripMenuItem_Click;
            //
            // correctAlbumToolStripMenuItem
            //
            correctAlbumToolStripMenuItem.Name = "correctAlbumToolStripMenuItem";
            correctAlbumToolStripMenuItem.Size = new Size(212, 22);
            correctAlbumToolStripMenuItem.Text = "Correct Album";
            correctAlbumToolStripMenuItem.Click += correctAlbumToolStripMenuItem_Click;
            //
            // correctSongToolStripMenuItem
            //
            correctSongToolStripMenuItem.Name = "correctSongToolStripMenuItem";
            correctSongToolStripMenuItem.Size = new Size(212, 22);
            correctSongToolStripMenuItem.Text = "Correct Song";
            correctSongToolStripMenuItem.Click += correctSongToolStripMenuItem_Click;
            //
            // removeSongToolMenuItem1
            //
            removeSongToolMenuItem1.Name = "removeSongToolMenuItem1";
            removeSongToolMenuItem1.Size = new Size(212, 22);
            removeSongToolMenuItem1.Text = "Remove Song";
            removeSongToolMenuItem1.Click += removeSongToolMenuItem1_Click;
            //
            // toolStripSeparator2
            //
            toolStripSeparator2.Name = "toolStripSeparator2";
            toolStripSeparator2.Size = new Size(209, 6);
            //
            // RestartBadItems
            //
            RestartBadItems.Name = "RestartBadItems";
            RestartBadItems.Size = new Size(212, 22);
            RestartBadItems.Text = "Restart Broken Downloads";
            RestartBadItems.Click += RestartBadItems_Click;
            //
            // lbl_status
            //
            lbl_status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lbl_status.AutoEllipsis = true;
            lbl_status.Location = new Point(12, 480);
            lbl_status.Name = "lbl_status";
            lbl_status.Size = new Size(622, 28);
            lbl_status.TabIndex = 18;
            lbl_status.TextAlign = ContentAlignment.MiddleLeft;
            //
            // timer_count
            //
            timer_count.Enabled = true;
            timer_count.Interval = 10000;
            timer_count.Tick += timer_count_Tick;
            //
            // webView21
            //
            webView21.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            webView21.AllowExternalDrop = true;
            webView21.CreationProperties = null;
            webView21.DefaultBackgroundColor = Color.White;
            webView21.Location = new Point(849, 479);
            webView21.Name = "webView21";
            webView21.Size = new Size(19, 29);
            webView21.TabIndex = 19;
            webView21.Visible = false;
            webView21.ZoomFactor = 1D;
            webView21.NavigationCompleted += webView21_NavigationCompleted;
            //
            // Form1
            //
            AcceptButton = btn_GetAlbum;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(880, 520);
            Controls.Add(btn_URLHelp);
            Controls.Add(btn_CookieHelp);
            Controls.Add(chk_Cookies);
            Controls.Add(button1);
            Controls.Add(btn_ForgetCookies);
            Controls.Add(txt_Cookies);
            Controls.Add(label3);
            Controls.Add(webView21);
            Controls.Add(btn_GetArtist);
            Controls.Add(lbl_status);
            Controls.Add(btn_Resume);
            Controls.Add(btn_Pause);
            Controls.Add(btn_ClearFinished);
            Controls.Add(button2);
            Controls.Add(txt_Dir);
            Controls.Add(label2);
            Controls.Add(card_downloads);
            Controls.Add(btn_GetAlbum);
            Controls.Add(bar_adding);
            Controls.Add(txt_URL);
            Controls.Add(label1);
            MinimumSize = new Size(818, 497);
            Name = "Form1";
            Text = "YouTube Album Downloader v3.0";
            FormClosing += Form1_FormClosing;
            Load += Form1_Load;
            card_downloads.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgv_downloads).EndInit();
            contextMenuStrip1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)webView21).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label label1;
        private ThemedTextBox txt_URL;
        private ThemedButton btn_GetAlbum;
        private ThemedProgressBar bar_adding;
        private CardPanel card_downloads;
        private ThemedGrid dgv_downloads;
        private Label label2;
        private ThemedTextBox txt_Dir;
        private ThemedButton button2;
        private System.Windows.Forms.Timer timer1;
        private System.Windows.Forms.Timer timer_tag;
        private System.Windows.Forms.Timer timer_convert;
        private ThemedButton btn_Pause;
        private ThemedButton btn_Resume;
        private ThemedButton btn_ClearFinished;
        private ContextMenuStrip contextMenuStrip1;
        private ToolStripMenuItem menu_cleardata;
        private ToolStripMenuItem openDataFileToolStripMenuItem;
        private ToolStripMenuItem RestartBadItems;
        private Label lbl_status;
        private System.Windows.Forms.Timer timer_count;
        private ToolStripMenuItem saveTableToolStripMenuItem;
        public Button btn_GetArtist;
        private Button button3;
        private Microsoft.Web.WebView2.WinForms.WebView2 webView21;
        private ThemedTextBox txt_Cookies;
        private Label label3;
        private ThemedButton button1;
        private ThemedCheckBox chk_Cookies;
        private ThemedButton btn_CookieHelp;
        private ThemedButton btn_ForgetCookies;
        private ThemedButton btn_URLHelp;
        private ToolStripMenuItem correctArtistToolStripMenuItem;
        private ToolStripMenuItem correctAlbumToolStripMenuItem;
        private ToolStripMenuItem correctSongToolStripMenuItem;
        private DataGridViewTextBoxColumn Artist;
        private DataGridViewTextBoxColumn Album;
        private DataGridViewTextBoxColumn SongNum;
        private DataGridViewTextBoxColumn Song;
        private DataGridViewTextBoxColumn Duration;
        private DataGridViewTextBoxColumn Link;
        private DataGridViewTextBoxColumn DL;
        private DataGridViewTextBoxColumn Tagged;
        private DataGridViewTextBoxColumn Converted;
        private ToolStripSeparator toolStripSeparator1;
        private ToolStripSeparator toolStripSeparator2;
        private ToolStripMenuItem removeSongToolMenuItem1;
    }
}
