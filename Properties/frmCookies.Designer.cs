namespace YTPD.Properties
{
    partial class frmCookies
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(frmCookies));
            lbl_Easiest = new Label();
            txt_Easiest = new TextBox();
            label1 = new Label();
            textBox1 = new TextBox();
            label2 = new Label();
            label3 = new Label();
            textBox2 = new TextBox();
            pictureBox1 = new PictureBox();
            label4 = new Label();
            textBox3 = new TextBox();
            btn_Chrome = new ThemedButton();
            btn_Firefox = new ThemedButton();
            label5 = new Label();
            textBox4 = new TextBox();
            label6 = new Label();
            textBox5 = new TextBox();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            SuspendLayout();
            //
            // lbl_Easiest
            //
            lbl_Easiest.AutoSize = true;
            lbl_Easiest.Location = new Point(20, 16);
            lbl_Easiest.Name = "lbl_Easiest";
            lbl_Easiest.Size = new Size(76, 15);
            lbl_Easiest.TabIndex = 14;
            lbl_Easiest.Text = "Easiest way:";
            //
            // txt_Easiest
            //
            txt_Easiest.BorderStyle = BorderStyle.None;
            txt_Easiest.Location = new Point(20, 36);
            txt_Easiest.Multiline = true;
            txt_Easiest.Name = "txt_Easiest";
            txt_Easiest.ReadOnly = true;
            txt_Easiest.Size = new Size(464, 64);
            txt_Easiest.TabIndex = 15;
            txt_Easiest.TabStop = false;
            txt_Easiest.Text = "Sign in to YouTube in Firefox and tick \"Use Cookies\". No cookie file needed: for songs that YouTube refuses without an account, the app then uses that login. Chrome and Edge usually don't allow this on Windows, use a cookie file with them (steps below).";
            //
            // label1
            //
            label1.AutoSize = true;
            label1.Location = new Point(13, 114);
            label1.Name = "label1";
            label1.Size = new Size(0, 15);
            label1.TabIndex = 0;
            //
            // label2
            //
            label2.AutoSize = true;
            label2.Location = new Point(20, 112);
            label2.Name = "label2";
            label2.Size = new Size(65, 15);
            label2.TabIndex = 1;
            label2.Text = "Overview:";
            //
            // textBox1
            //
            textBox1.BorderStyle = BorderStyle.None;
            textBox1.Location = new Point(20, 132);
            textBox1.Multiline = true;
            textBox1.Name = "textBox1";
            textBox1.ReadOnly = true;
            textBox1.Size = new Size(464, 64);
            textBox1.TabIndex = 2;
            textBox1.TabStop = false;
            textBox1.Text = resources.GetString("textBox1.Text");
            //
            // label3
            //
            label3.AutoSize = true;
            label3.Location = new Point(20, 208);
            label3.Name = "label3";
            label3.Size = new Size(46, 15);
            label3.TabIndex = 3;
            label3.Text = "Step 1:";
            //
            // textBox2
            //
            textBox2.BorderStyle = BorderStyle.None;
            textBox2.Location = new Point(20, 228);
            textBox2.Multiline = true;
            textBox2.Name = "textBox2";
            textBox2.ReadOnly = true;
            textBox2.Size = new Size(464, 32);
            textBox2.TabIndex = 4;
            textBox2.TabStop = false;
            textBox2.Text = "Right-click the grid on the YouTube Album Downloader application and select \"Open Data Folder\". Copy the location of this folder directory.";
            //
            // pictureBox1
            //
            pictureBox1.Image = Resources._2025_09_11_21_34;
            pictureBox1.InitialImage = Resources._2025_09_11_21_34;
            pictureBox1.Location = new Point(20, 268);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(464, 152);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabIndex = 5;
            pictureBox1.TabStop = false;
            pictureBox1.Click += pictureBox1_Click;
            //
            // label4
            //
            label4.AutoSize = true;
            label4.Location = new Point(20, 432);
            label4.Name = "label4";
            label4.Size = new Size(46, 15);
            label4.TabIndex = 6;
            label4.Text = "Step 2:";
            //
            // textBox3
            //
            textBox3.BorderStyle = BorderStyle.None;
            textBox3.Location = new Point(20, 452);
            textBox3.Multiline = true;
            textBox3.Name = "textBox3";
            textBox3.ReadOnly = true;
            textBox3.Size = new Size(464, 32);
            textBox3.TabIndex = 7;
            textBox3.TabStop = false;
            textBox3.Text = "Download the extension for either browser below. Generally, if you're not using Firefox, then use the Chrome extension.";
            //
            // btn_Chrome
            //
            btn_Chrome.Location = new Point(20, 492);
            btn_Chrome.Name = "btn_Chrome";
            btn_Chrome.Size = new Size(100, 32);
            btn_Chrome.TabIndex = 8;
            btn_Chrome.Text = "Chrome";
            btn_Chrome.Click += btn_Chrome_Click;
            //
            // btn_Firefox
            //
            btn_Firefox.Location = new Point(128, 492);
            btn_Firefox.Name = "btn_Firefox";
            btn_Firefox.Size = new Size(100, 32);
            btn_Firefox.TabIndex = 9;
            btn_Firefox.Text = "Firefox";
            btn_Firefox.Click += btn_Firefox_Click;
            //
            // label5
            //
            label5.AutoSize = true;
            label5.Location = new Point(20, 540);
            label5.Name = "label5";
            label5.Size = new Size(46, 15);
            label5.TabIndex = 10;
            label5.Text = "Step 3:";
            //
            // textBox4
            //
            textBox4.BorderStyle = BorderStyle.None;
            textBox4.Location = new Point(20, 560);
            textBox4.Multiline = true;
            textBox4.Name = "textBox4";
            textBox4.ReadOnly = true;
            textBox4.Size = new Size(464, 48);
            textBox4.TabIndex = 11;
            textBox4.TabStop = false;
            textBox4.Text = resources.GetString("textBox4.Text");
            //
            // label6
            //
            label6.AutoSize = true;
            label6.Location = new Point(20, 620);
            label6.Name = "label6";
            label6.Size = new Size(46, 15);
            label6.TabIndex = 12;
            label6.Text = "Step 4:";
            //
            // textBox5
            //
            textBox5.BorderStyle = BorderStyle.None;
            textBox5.Location = new Point(20, 640);
            textBox5.Multiline = true;
            textBox5.Name = "textBox5";
            textBox5.ReadOnly = true;
            textBox5.Size = new Size(464, 48);
            textBox5.TabIndex = 13;
            textBox5.TabStop = false;
            textBox5.Text = resources.GetString("textBox5.Text");
            //
            // frmCookies
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(504, 704);
            Controls.Add(textBox5);
            Controls.Add(label6);
            Controls.Add(textBox4);
            Controls.Add(label5);
            Controls.Add(btn_Firefox);
            Controls.Add(btn_Chrome);
            Controls.Add(textBox3);
            Controls.Add(label4);
            Controls.Add(pictureBox1);
            Controls.Add(textBox2);
            Controls.Add(label3);
            Controls.Add(label2);
            Controls.Add(textBox1);
            Controls.Add(label1);
            Controls.Add(txt_Easiest);
            Controls.Add(lbl_Easiest);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "frmCookies";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "How to use cookies";
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lbl_Easiest;
        private TextBox txt_Easiest;
        private Label label1;
        private TextBox textBox1;
        private Label label2;
        private Label label3;
        private TextBox textBox2;
        private PictureBox pictureBox1;
        private Label label4;
        private TextBox textBox3;
        private ThemedButton btn_Chrome;
        private ThemedButton btn_Firefox;
        private Label label5;
        private TextBox textBox4;
        private Label label6;
        private TextBox textBox5;
    }
}
