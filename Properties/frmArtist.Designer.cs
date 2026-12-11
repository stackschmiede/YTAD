namespace YTPD.Properties
{
    partial class frmArtist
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
            lblArtist = new Label();
            card_albums = new CardPanel();
            dataDisco = new ThemedGrid();
            Select = new DataGridViewCheckBoxColumn();
            AlbumName = new DataGridViewTextBoxColumn();
            Playlist = new DataGridViewTextBoxColumn();
            btn_Process = new ThemedButton();
            label1 = new Label();
            card_albums.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataDisco).BeginInit();
            SuspendLayout();
            //
            // lblArtist
            //
            lblArtist.AutoEllipsis = true;
            lblArtist.Location = new Point(16, 12);
            lblArtist.Name = "lblArtist";
            lblArtist.Size = new Size(588, 32);
            lblArtist.TabIndex = 0;
            lblArtist.Text = "Loading artist data...";
            lblArtist.TextAlign = ContentAlignment.MiddleLeft;
            //
            // card_albums
            //
            card_albums.Controls.Add(dataDisco);
            card_albums.Location = new Point(16, 52);
            card_albums.Name = "card_albums";
            card_albums.Size = new Size(588, 316);
            card_albums.TabIndex = 1;
            //
            // dataDisco
            //
            dataDisco.AccessibleName = "Albums";
            dataDisco.AllowUserToAddRows = false;
            dataDisco.Columns.AddRange(new DataGridViewColumn[] { Select, AlbumName, Playlist });
            dataDisco.Dock = DockStyle.Fill;
            dataDisco.Location = new Point(0, 0);
            dataDisco.Name = "dataDisco";
            dataDisco.Size = new Size(588, 316);
            dataDisco.TabIndex = 0;
            //
            // Select
            //
            Select.HeaderText = "Select";
            Select.Name = "Select";
            Select.Width = 64;
            //
            // AlbumName
            //
            AlbumName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            AlbumName.HeaderText = "Album Name";
            AlbumName.Name = "AlbumName";
            //
            // Playlist
            //
            Playlist.HeaderText = "Playlist";
            Playlist.Name = "Playlist";
            Playlist.Visible = false;
            //
            // label1
            //
            label1.Location = new Point(16, 384);
            label1.Name = "label1";
            label1.Size = new Size(472, 32);
            label1.TabIndex = 2;
            label1.Text = "Select one or more albums above, then wait a few minutes while we process the albums.";
            label1.TextAlign = ContentAlignment.MiddleLeft;
            //
            // btn_Process
            //
            btn_Process.Kind = ButtonKind.Accent;
            btn_Process.Location = new Point(504, 384);
            btn_Process.Name = "btn_Process";
            btn_Process.Size = new Size(100, 32);
            btn_Process.TabIndex = 3;
            btn_Process.Text = "Process";
            btn_Process.Click += btn_Process_Click;
            //
            // frmArtist
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(620, 432);
            Controls.Add(label1);
            Controls.Add(btn_Process);
            Controls.Add(card_albums);
            Controls.Add(lblArtist);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "frmArtist";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Bulk Add Artist Albums";
            FormClosing += frmArtist_FormClosing;
            Load += frmArtist_Load;
            card_albums.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dataDisco).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblArtist;
        private CardPanel card_albums;
        private ThemedGrid dataDisco;
        private ThemedButton btn_Process;
        private DataGridViewCheckBoxColumn Select;
        private DataGridViewTextBoxColumn AlbumName;
        private DataGridViewTextBoxColumn Playlist;
        private Label label1;
    }
}
