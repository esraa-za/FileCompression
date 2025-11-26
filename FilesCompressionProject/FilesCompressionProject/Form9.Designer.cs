
namespace FilesCompressionProject
{
    partial class Form9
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
            this.btnExtractSingleFile = new System.Windows.Forms.Button();
            this.btnBack = new System.Windows.Forms.Button();
            this.btnPause = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnDeCompressFiles = new System.Windows.Forms.Button();
            this.btnCompressFiles = new System.Windows.Forms.Button();
            this.openFileDialog1 = new System.Windows.Forms.OpenFileDialog();
            this.btnExit = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // progressBarFiles
            // 
            this.progressBarFiles.Location = new System.Drawing.Point(388, 69);
            this.progressBarFiles.Name = "progressBarFiles";
            this.progressBarFiles.Size = new System.Drawing.Size(412, 23);
            this.progressBarFiles.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
            this.progressBarFiles.TabIndex = 19;
            // 
            // btnExtractSingleFile
            // 
            this.btnExtractSingleFile.BackColor = System.Drawing.Color.Turquoise;
            this.btnExtractSingleFile.Font = new System.Drawing.Font("Tahoma", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnExtractSingleFile.Location = new System.Drawing.Point(66, 228);
            this.btnExtractSingleFile.Name = "btnExtractSingleFile";
            this.btnExtractSingleFile.Size = new System.Drawing.Size(173, 70);
            this.btnExtractSingleFile.TabIndex = 18;
            this.btnExtractSingleFile.Text = "Extract One File  ";
            this.btnExtractSingleFile.UseVisualStyleBackColor = false;
            this.btnExtractSingleFile.Click += new System.EventHandler(this.btnExtractSingleFile_Click);
            // 
            // btnBack
            // 
            this.btnBack.BackColor = System.Drawing.Color.MediumSpringGreen;
            this.btnBack.Font = new System.Drawing.Font("Tahoma", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnBack.Location = new System.Drawing.Point(656, 392);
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
            this.btnPause.Font = new System.Drawing.Font("Tahoma", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPause.Location = new System.Drawing.Point(66, 406);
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
            this.btnCancel.Font = new System.Drawing.Font("Tahoma", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCancel.Location = new System.Drawing.Point(66, 317);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(173, 70);
            this.btnCancel.TabIndex = 15;
            this.btnCancel.Text = "Cancel Operation";
            this.btnCancel.UseVisualStyleBackColor = false;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnDeCompressFiles
            // 
            this.btnDeCompressFiles.BackColor = System.Drawing.Color.Turquoise;
            this.btnDeCompressFiles.Font = new System.Drawing.Font("Tahoma", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDeCompressFiles.Location = new System.Drawing.Point(66, 138);
            this.btnDeCompressFiles.Name = "btnDeCompressFiles";
            this.btnDeCompressFiles.Size = new System.Drawing.Size(173, 70);
            this.btnDeCompressFiles.TabIndex = 14;
            this.btnDeCompressFiles.Text = "Choose FilesCompress To DeCompress";
            this.btnDeCompressFiles.UseVisualStyleBackColor = false;
            this.btnDeCompressFiles.Click += new System.EventHandler(this.btnDeCompressFiles_Click);
            // 
            // btnCompressFiles
            // 
            this.btnCompressFiles.BackColor = System.Drawing.Color.Turquoise;
            this.btnCompressFiles.Font = new System.Drawing.Font("Tahoma", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCompressFiles.Location = new System.Drawing.Point(66, 48);
            this.btnCompressFiles.Name = "btnCompressFiles";
            this.btnCompressFiles.Size = new System.Drawing.Size(173, 70);
            this.btnCompressFiles.TabIndex = 13;
            this.btnCompressFiles.Text = "Choose Files To Compress";
            this.btnCompressFiles.UseVisualStyleBackColor = false;
            this.btnCompressFiles.Click += new System.EventHandler(this.btnCompressFiles_Click);
            // 
            // openFileDialog1
            // 
            this.openFileDialog1.FileName = "openFileDialog1";
            // 
            // btnExit
            // 
            this.btnExit.BackColor = System.Drawing.Color.MediumSpringGreen;
            this.btnExit.Font = new System.Drawing.Font("Tahoma", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnExit.Location = new System.Drawing.Point(444, 392);
            this.btnExit.Name = "btnExit";
            this.btnExit.Size = new System.Drawing.Size(173, 70);
            this.btnExit.TabIndex = 20;
            this.btnExit.Text = "Exit";
            this.btnExit.UseVisualStyleBackColor = false;
            this.btnExit.Click += new System.EventHandler(this.btnExit_Click);
            // 
            // Form9
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.ClientSize = new System.Drawing.Size(877, 492);
            this.Controls.Add(this.progressBarFiles);
            this.Controls.Add(this.btnExtractSingleFile);
            this.Controls.Add(this.btnBack);
            this.Controls.Add(this.btnPause);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnDeCompressFiles);
            this.Controls.Add(this.btnCompressFiles);
            this.Controls.Add(this.btnExit);
            this.Name = "Form9";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "ShannonFano Data Compression and DeCompression";
            this.Load += new System.EventHandler(this.Form9_Load);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.ProgressBar progressBarFiles;
        private System.Windows.Forms.Button btnExtractSingleFile;
        private System.Windows.Forms.Button btnBack;
        private System.Windows.Forms.Button btnPause;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnDeCompressFiles;
        private System.Windows.Forms.Button btnCompressFiles;
        private System.Windows.Forms.OpenFileDialog openFileDialog1;
        private System.Windows.Forms.Button btnExit;
    }
}