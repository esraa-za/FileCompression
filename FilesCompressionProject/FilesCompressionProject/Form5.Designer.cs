namespace FilesCompressionProject
{
    partial class Form5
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
            this.progressBarFiles = new System.Windows.Forms.ProgressBar();
            this.btnBack = new System.Windows.Forms.Button();
            this.btnPause = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnDeCompressFolder = new System.Windows.Forms.Button();
            this.btnCompressFolder = new System.Windows.Forms.Button();
            this.btnExit = new System.Windows.Forms.Button();
            this.btnExtractSingleFile = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // progressBarFiles
            // 
            this.progressBarFiles.Location = new System.Drawing.Point(367, 65);
            this.progressBarFiles.Name = "progressBarFiles";
            this.progressBarFiles.Size = new System.Drawing.Size(471, 23);
            this.progressBarFiles.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
            this.progressBarFiles.TabIndex = 18;
            // 
            // btnBack
            // 
            this.btnBack.BackColor = System.Drawing.Color.MediumSpringGreen;
            this.btnBack.Location = new System.Drawing.Point(647, 410);
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(173, 70);
            this.btnBack.TabIndex = 17;
            this.btnBack.Text = "Back";
            this.btnBack.UseVisualStyleBackColor = false;
            this.btnBack.Click += new System.EventHandler(this.btnBack_Click);
            // 
            // btnPause
            // 
            this.btnPause.BackColor = System.Drawing.Color.Turquoise;
            this.btnPause.Location = new System.Drawing.Point(77, 410);
            this.btnPause.Name = "btnPause";
            this.btnPause.Size = new System.Drawing.Size(173, 70);
            this.btnPause.TabIndex = 16;
            this.btnPause.Text = "Pause";
            this.btnPause.UseVisualStyleBackColor = false;
            this.btnPause.Click += new System.EventHandler(this.btnPause_Click);
            // 
            // btnCancel
            // 
            this.btnCancel.BackColor = System.Drawing.Color.Turquoise;
            this.btnCancel.Location = new System.Drawing.Point(77, 315);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(173, 70);
            this.btnCancel.TabIndex = 15;
            this.btnCancel.Text = "Cancel Operation";
            this.btnCancel.UseVisualStyleBackColor = false;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnDeCompressFolder
            // 
            this.btnDeCompressFolder.BackColor = System.Drawing.Color.Turquoise;
            this.btnDeCompressFolder.Location = new System.Drawing.Point(77, 123);
            this.btnDeCompressFolder.Name = "btnDeCompressFolder";
            this.btnDeCompressFolder.Size = new System.Drawing.Size(173, 82);
            this.btnDeCompressFolder.TabIndex = 14;
            this.btnDeCompressFolder.Text = "Choose FolderCompress To DeCompress";
            this.btnDeCompressFolder.UseVisualStyleBackColor = false;
            this.btnDeCompressFolder.Click += new System.EventHandler(this.btnDeCompressFolder_Click);
            // 
            // btnCompressFolder
            // 
            this.btnCompressFolder.BackColor = System.Drawing.Color.Turquoise;
            this.btnCompressFolder.Location = new System.Drawing.Point(77, 37);
            this.btnCompressFolder.Name = "btnCompressFolder";
            this.btnCompressFolder.Size = new System.Drawing.Size(173, 70);
            this.btnCompressFolder.TabIndex = 13;
            this.btnCompressFolder.Text = "Choose Folder To Compress";
            this.btnCompressFolder.UseVisualStyleBackColor = false;
            this.btnCompressFolder.Click += new System.EventHandler(this.btnCompressFolder_Click);
            // 
            // btnExit
            // 
            this.btnExit.BackColor = System.Drawing.Color.MediumSpringGreen;
            this.btnExit.Location = new System.Drawing.Point(438, 410);
            this.btnExit.Name = "btnExit";
            this.btnExit.Size = new System.Drawing.Size(173, 70);
            this.btnExit.TabIndex = 19;
            this.btnExit.Text = "Exit";
            this.btnExit.UseVisualStyleBackColor = false;
            this.btnExit.Click += new System.EventHandler(this.btnExit_Click);
            // 
            // btnExtractSingleFile
            // 
            this.btnExtractSingleFile.BackColor = System.Drawing.Color.Turquoise;
            this.btnExtractSingleFile.Font = new System.Drawing.Font("Tahoma", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnExtractSingleFile.Location = new System.Drawing.Point(77, 225);
            this.btnExtractSingleFile.Name = "btnExtractSingleFile";
            this.btnExtractSingleFile.Size = new System.Drawing.Size(173, 70);
            this.btnExtractSingleFile.TabIndex = 20;
            this.btnExtractSingleFile.Text = "Extract One File  ";
            this.btnExtractSingleFile.UseVisualStyleBackColor = false;
            this.btnExtractSingleFile.Click += new System.EventHandler(this.btnExtractSingleFile_Click);
            // 
            // Form5
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(877, 492);
            this.Controls.Add(this.btnExtractSingleFile);
            this.Controls.Add(this.btnExit);
            this.Controls.Add(this.progressBarFiles);
            this.Controls.Add(this.btnBack);
            this.Controls.Add(this.btnPause);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnDeCompressFolder);
            this.Controls.Add(this.btnCompressFolder);
            this.Font = new System.Drawing.Font("Tahoma", 8F, System.Drawing.FontStyle.Bold);
            this.Name = "Form5";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Huffman Data Compression and DeCompression";
            this.Load += new System.EventHandler(this.Form5_Load);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.ProgressBar progressBarFiles;
        private System.Windows.Forms.Button btnBack;
        private System.Windows.Forms.Button btnPause;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnDeCompressFolder;
        private System.Windows.Forms.Button btnCompressFolder;
        private System.Windows.Forms.Button btnExit;
        private System.Windows.Forms.Button btnExtractSingleFile;
    }
}