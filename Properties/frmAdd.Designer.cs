namespace YTPD.Properties
{
    partial class frmAdd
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
            chk_AllAlbums = new ThemedCheckBox();
            card_albums = new CardPanel();
            grid_albums = new ThemedGrid();
            col_AlbumAdd = new DataGridViewCheckBoxColumn();
            col_Album = new DataGridViewTextBoxColumn();
            col_Kind = new DataGridViewTextBoxColumn();
            col_Year = new DataGridViewTextBoxColumn();
            chk_AllSongs = new ThemedCheckBox();
            bar_songs = new ThemedProgressBar();
            card_songs = new CardPanel();
            grid_songs = new ThemedGrid();
            col_SongAdd = new DataGridViewCheckBoxColumn();
            col_Number = new DataGridViewTextBoxColumn();
            col_Song = new DataGridViewTextBoxColumn();
            col_Artist = new DataGridViewTextBoxColumn();
            col_Duration = new DataGridViewTextBoxColumn();
            lbl_Selected = new Label();
            btn_Cancel = new ThemedButton();
            btn_AddToList = new ThemedButton();
            card_albums.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)grid_albums).BeginInit();
            card_songs.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)grid_songs).BeginInit();
            SuspendLayout();
            //
            // lbl_Title
            //
            lbl_Title.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lbl_Title.AutoEllipsis = true;
            lbl_Title.Location = new Point(16, 10);
            lbl_Title.Name = "lbl_Title";
            lbl_Title.Size = new Size(908, 30);
            lbl_Title.TabIndex = 0;
            lbl_Title.Text = "Add songs";
            lbl_Title.TextAlign = ContentAlignment.MiddleLeft;
            //
            // lbl_Hint
            //
            lbl_Hint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lbl_Hint.AutoEllipsis = true;
            lbl_Hint.Location = new Point(16, 40);
            lbl_Hint.Name = "lbl_Hint";
            lbl_Hint.Size = new Size(908, 22);
            lbl_Hint.TabIndex = 1;
            lbl_Hint.TextAlign = ContentAlignment.MiddleLeft;
            //
            // chk_AllAlbums
            //
            chk_AllAlbums.AutoCheck = false;
            chk_AllAlbums.Location = new Point(16, 68);
            chk_AllAlbums.Name = "chk_AllAlbums";
            chk_AllAlbums.Size = new Size(380, 28);
            chk_AllAlbums.TabIndex = 2;
            chk_AllAlbums.Text = "All albums";
            chk_AllAlbums.ThreeState = true;
            chk_AllAlbums.Click += chk_AllAlbums_Click;
            //
            // card_albums
            //
            card_albums.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            card_albums.Controls.Add(grid_albums);
            card_albums.Location = new Point(16, 100);
            card_albums.Name = "card_albums";
            card_albums.Size = new Size(380, 392);
            card_albums.TabIndex = 3;
            //
            // grid_albums
            //
            grid_albums.AccessibleName = "Albums";
            grid_albums.AllowUserToAddRows = false;
            grid_albums.AllowUserToDeleteRows = false;
            grid_albums.Columns.AddRange(new DataGridViewColumn[] { col_AlbumAdd, col_Album, col_Kind, col_Year });
            grid_albums.Dock = DockStyle.Fill;
            grid_albums.Location = new Point(0, 0);
            grid_albums.MultiSelect = false;
            grid_albums.Name = "grid_albums";
            grid_albums.ReadOnly = true;
            grid_albums.Size = new Size(380, 392);
            grid_albums.TabIndex = 0;
            //
            // col_AlbumAdd
            //
            col_AlbumAdd.HeaderText = "Add";
            col_AlbumAdd.Name = "col_AlbumAdd";
            col_AlbumAdd.ThreeState = true;
            col_AlbumAdd.Width = 52;
            //
            // col_Album
            //
            col_Album.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            col_Album.HeaderText = "Album";
            col_Album.Name = "col_Album";
            col_Album.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // col_Kind
            //
            col_Kind.HeaderText = "Type";
            col_Kind.Name = "col_Kind";
            col_Kind.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Kind.Width = 64;
            //
            // col_Year
            //
            col_Year.HeaderText = "Year";
            col_Year.Name = "col_Year";
            col_Year.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Year.Width = 56;
            //
            // chk_AllSongs
            //
            chk_AllSongs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            chk_AllSongs.AutoCheck = false;
            chk_AllSongs.Enabled = false;
            chk_AllSongs.Location = new Point(408, 68);
            chk_AllSongs.Name = "chk_AllSongs";
            chk_AllSongs.Size = new Size(516, 28);
            chk_AllSongs.TabIndex = 4;
            chk_AllSongs.Text = "Songs";
            chk_AllSongs.ThreeState = true;
            chk_AllSongs.Click += chk_AllSongs_Click;
            //
            // bar_songs
            //
            bar_songs.AccessibleName = "Reading the songs";
            bar_songs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            bar_songs.Location = new Point(408, 96);
            bar_songs.Name = "bar_songs";
            bar_songs.Size = new Size(516, 3);
            bar_songs.Visible = false;
            //
            // card_songs
            //
            card_songs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            card_songs.Controls.Add(grid_songs);
            card_songs.Location = new Point(408, 100);
            card_songs.Name = "card_songs";
            card_songs.Size = new Size(516, 392);
            card_songs.TabIndex = 5;
            //
            // grid_songs
            //
            grid_songs.AccessibleName = "Songs";
            grid_songs.AllowUserToAddRows = false;
            grid_songs.AllowUserToDeleteRows = false;
            grid_songs.Columns.AddRange(new DataGridViewColumn[] { col_SongAdd, col_Number, col_Song, col_Artist, col_Duration });
            grid_songs.Dock = DockStyle.Fill;
            grid_songs.Location = new Point(0, 0);
            grid_songs.MultiSelect = false;
            grid_songs.Name = "grid_songs";
            grid_songs.ReadOnly = true;
            grid_songs.Size = new Size(516, 392);
            grid_songs.TabIndex = 0;
            //
            // col_SongAdd
            //
            col_SongAdd.HeaderText = "Add";
            col_SongAdd.Name = "col_SongAdd";
            col_SongAdd.ThreeState = true;
            col_SongAdd.Width = 52;
            //
            // col_Number
            //
            col_Number.HeaderText = "#";
            col_Number.Name = "col_Number";
            col_Number.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Number.Width = 48;
            //
            // col_Song
            //
            col_Song.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            col_Song.HeaderText = "Song";
            col_Song.Name = "col_Song";
            col_Song.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // col_Artist
            //
            col_Artist.HeaderText = "Artist";
            col_Artist.Name = "col_Artist";
            col_Artist.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Artist.Visible = false;
            col_Artist.Width = 140;
            //
            // col_Duration
            //
            col_Duration.HeaderText = "Duration";
            col_Duration.Name = "col_Duration";
            col_Duration.SortMode = DataGridViewColumnSortMode.NotSortable;
            col_Duration.Width = 80;
            //
            // lbl_Selected
            //
            lbl_Selected.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lbl_Selected.AutoEllipsis = true;
            lbl_Selected.Location = new Point(16, 508);
            lbl_Selected.Name = "lbl_Selected";
            lbl_Selected.Size = new Size(680, 32);
            lbl_Selected.TabIndex = 6;
            lbl_Selected.TextAlign = ContentAlignment.MiddleLeft;
            //
            // btn_Cancel
            //
            btn_Cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_Cancel.DialogResult = DialogResult.Cancel;
            btn_Cancel.Location = new Point(712, 508);
            btn_Cancel.Name = "btn_Cancel";
            btn_Cancel.Size = new Size(100, 32);
            btn_Cancel.TabIndex = 7;
            btn_Cancel.Text = "Cancel";
            //
            // btn_AddToList
            //
            btn_AddToList.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_AddToList.Enabled = false;
            btn_AddToList.Kind = ButtonKind.Accent;
            btn_AddToList.Location = new Point(824, 508);
            btn_AddToList.Name = "btn_AddToList";
            btn_AddToList.Size = new Size(100, 32);
            btn_AddToList.TabIndex = 8;
            btn_AddToList.Text = "Add to list";
            btn_AddToList.Click += btn_AddToList_Click;
            //
            // frmAdd
            //
            AcceptButton = btn_AddToList;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = btn_Cancel;
            ClientSize = new Size(940, 556);
            Controls.Add(btn_AddToList);
            Controls.Add(btn_Cancel);
            Controls.Add(lbl_Selected);
            Controls.Add(card_songs);
            Controls.Add(bar_songs);
            Controls.Add(chk_AllSongs);
            Controls.Add(card_albums);
            Controls.Add(chk_AllAlbums);
            Controls.Add(lbl_Hint);
            Controls.Add(lbl_Title);
            MinimizeBox = false;
            Name = "frmAdd";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Add songs";
            card_albums.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)grid_albums).EndInit();
            card_songs.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)grid_songs).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Label lbl_Title;
        private Label lbl_Hint;
        private ThemedCheckBox chk_AllAlbums;
        private CardPanel card_albums;
        private ThemedGrid grid_albums;
        private DataGridViewCheckBoxColumn col_AlbumAdd;
        private DataGridViewTextBoxColumn col_Album;
        private DataGridViewTextBoxColumn col_Kind;
        private DataGridViewTextBoxColumn col_Year;
        private ThemedCheckBox chk_AllSongs;
        private ThemedProgressBar bar_songs;
        private CardPanel card_songs;
        private ThemedGrid grid_songs;
        private DataGridViewCheckBoxColumn col_SongAdd;
        private DataGridViewTextBoxColumn col_Number;
        private DataGridViewTextBoxColumn col_Song;
        private DataGridViewTextBoxColumn col_Artist;
        private DataGridViewTextBoxColumn col_Duration;
        private Label lbl_Selected;
        private ThemedButton btn_Cancel;
        private ThemedButton btn_AddToList;
    }
}
