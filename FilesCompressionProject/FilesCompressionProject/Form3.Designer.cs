namespace FilesCompressionProject
{
    partial class Form3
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
            this.btnCompressOneFile = new System.Windows.Forms.Button();
            this.btnDeCompressOneFile = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnPause = new System.Windows.Forms.Button();
            this.btnBack = new System.Windows.Forms.Button();
            this.progressBarFile = new System.Windows.Forms.ProgressBar();
            this.openFileDialog1 = new System.Windows.Forms.OpenFileDialog();
            this.btnExit = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // btnCompressOneFile
            // 
            this.btnCompressOneFile.BackColor = System.Drawing.Color.Turquoise;
            this.btnCompressOneFile.Location = new System.Drawing.Point(127, 39);
            this.btnCompressOneFile.Name = "btnCompressOneFile";
            this.btnCompressOneFile.Size = new System.Drawing.Size(173, 70);
            this.btnCompressOneFile.TabIndex = 0;
            this.btnCompressOneFile.Text = "Choose File To Compress";
            this.btnCompressOneFile.UseVisualStyleBackColor = false;
            this.btnCompressOneFile.Click += new System.EventHandler(this.btnCompressOneFile_Click);
            // 
            // btnDeCompressOneFile
            // 
            this.btnDeCompressOneFile.BackColor = System.Drawing.Color.Turquoise;
            this.btnDeCompressOneFile.Location = new System.Drawing.Point(127, 149);
            this.btnDeCompressOneFile.Name = "btnDeCompressOneFile";
            this.btnDeCompressOneFile.Size = new System.Drawing.Size(173, 70);
            this.btnDeCompressOneFile.TabIndex = 1;
            this.btnDeCompressOneFile.Text = "Choose FileCompress To DeCompress";
            this.btnDeCompressOneFile.UseVisualStyleBackColor = false;
            this.btnDeCompressOneFile.Click += new System.EventHandler(this.btnDeCompressOneFile_Click);
            // 
            // btnCancel
            // 
            this.btnCancel.BackColor = System.Drawing.Color.Turquoise;
            this.btnCancel.Location = new System.Drawing.Point(127, 250);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(173, 70);
            this.btnCancel.TabIndex = 2;
            this.btnCancel.Text = "Cancel Operation";
            this.btnCancel.UseVisualStyleBackColor = false;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnPause
            // 
            this.btnPause.BackColor = System.Drawing.Color.Turquoise;
            this.btnPause.Location = new System.Drawing.Point(127, 346);
            this.btnPause.Name = "btnPause";
            this.btnPause.Size = new System.Drawing.Size(173, 70);
            this.btnPause.TabIndex = 3;
            this.btnPause.Text = "Pause";
            this.btnPause.UseVisualStyleBackColor = false;
            this.btnPause.Click += new System.EventHandler(this.btnPause_Click);
            // 
            // btnBack
            // 
            this.btnBack.BackColor = System.Drawing.Color.MediumSpringGreen;
            this.btnBack.Location = new System.Drawing.Point(715, 346);
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(173, 70);
            this.btnBack.TabIndex = 4;
            this.btnBack.Text = "Back";
            this.btnBack.UseVisualStyleBackColor = false;
            this.btnBack.Click += new System.EventHandler(this.btnBack_Click);
            // 
            // progressBarFile
            // 
            this.progressBarFile.Location = new System.Drawing.Point(417, 67);
            this.progressBarFile.Name = "progressBarFile";
            this.progressBarFile.Size = new System.Drawing.Size(471, 23);
            this.progressBarFile.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
            this.progressBarFile.TabIndex = 12;
            // 
            // openFileDialog1
            // 
            this.openFileDialog1.FileName = "openFileDialog1";
            // 
            // btnExit
            // 
            this.btnExit.BackColor = System.Drawing.Color.MediumSpringGreen;
            this.btnExit.Location = new System.Drawing.Point(485, 346);
            this.btnExit.Name = "btnExit";
            this.btnExit.Size = new System.Drawing.Size(173, 70);
            this.btnExit.TabIndex = 13;
            this.btnExit.Text = "Exit";
            this.btnExit.UseVisualStyleBackColor = false;
            this.btnExit.Click += new System.EventHandler(this.btnExit_Click);
            // 
            // Form3
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(925, 434);
            this.Controls.Add(this.btnExit);
            this.Controls.Add(this.progressBarFile);
            this.Controls.Add(this.btnBack);
            this.Controls.Add(this.btnPause);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnDeCompressOneFile);
            this.Controls.Add(this.btnCompressOneFile);
            this.Font = new System.Drawing.Font("Tahoma", 8F, System.Drawing.FontStyle.Bold);
            this.Name = "Form3";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Huffman Data Compression and DeCompression";
            this.Load += new System.EventHandler(this.Form3_Load);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Button btnCompressOneFile;
        private System.Windows.Forms.Button btnDeCompressOneFile;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnPause;
        private System.Windows.Forms.Button btnBack;
        private System.Windows.Forms.ProgressBar progressBarFile;
        private System.Windows.Forms.OpenFileDialog openFileDialog1;
        private System.Windows.Forms.Button btnExit;
    }
}