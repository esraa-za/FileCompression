namespace FilesCompressionProject
{
    partial class Form2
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
            this.labFile = new System.Windows.Forms.Label();
            this.btnFile = new System.Windows.Forms.Button();
            this.labFiles = new System.Windows.Forms.Label();
            this.labFolder = new System.Windows.Forms.Label();
            this.btnFiles = new System.Windows.Forms.Button();
            this.btnFolder = new System.Windows.Forms.Button();
            this.btnBack = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // labFile
            // 
            this.labFile.AutoSize = true;
            this.labFile.Font = new System.Drawing.Font("Tahoma", 10F, System.Drawing.FontStyle.Bold);
            this.labFile.ForeColor = System.Drawing.Color.Turquoise;
            this.labFile.Location = new System.Drawing.Point(35, 74);
            this.labFile.Name = "labFile";
            this.labFile.Size = new System.Drawing.Size(388, 21);
            this.labFile.TabIndex = 0;
            this.labFile.Text = "Click To Compress and DeCompress One File";
            // 
            // btnFile
            // 
            this.btnFile.BackColor = System.Drawing.Color.Turquoise;
            this.btnFile.Location = new System.Drawing.Point(558, 56);
            this.btnFile.Name = "btnFile";
            this.btnFile.Size = new System.Drawing.Size(122, 60);
            this.btnFile.TabIndex = 1;
            this.btnFile.Text = "Click";
            this.btnFile.UseVisualStyleBackColor = false;
            this.btnFile.Click += new System.EventHandler(this.btnFile_Click);
            // 
            // labFiles
            // 
            this.labFiles.AutoSize = true;
            this.labFiles.Font = new System.Drawing.Font("Tahoma", 10F, System.Drawing.FontStyle.Bold);
            this.labFiles.ForeColor = System.Drawing.Color.Turquoise;
            this.labFiles.Location = new System.Drawing.Point(35, 194);
            this.labFiles.Name = "labFiles";
            this.labFiles.Size = new System.Drawing.Size(423, 21);
            this.labFiles.TabIndex = 2;
            this.labFiles.Text = "Click To Compress and DeCompress Mulitple File";
            // 
            // labFolder
            // 
            this.labFolder.AutoSize = true;
            this.labFolder.Font = new System.Drawing.Font("Tahoma", 10F, System.Drawing.FontStyle.Bold);
            this.labFolder.ForeColor = System.Drawing.Color.Turquoise;
            this.labFolder.Location = new System.Drawing.Point(35, 319);
            this.labFolder.Name = "labFolder";
            this.labFolder.Size = new System.Drawing.Size(373, 21);
            this.labFolder.TabIndex = 3;
            this.labFolder.Text = "Click To Compress and DeCompress Folder";
            // 
            // btnFiles
            // 
            this.btnFiles.BackColor = System.Drawing.Color.Turquoise;
            this.btnFiles.Location = new System.Drawing.Point(558, 176);
            this.btnFiles.Name = "btnFiles";
            this.btnFiles.Size = new System.Drawing.Size(122, 60);
            this.btnFiles.TabIndex = 4;
            this.btnFiles.Text = "Click";
            this.btnFiles.UseVisualStyleBackColor = false;
            this.btnFiles.Click += new System.EventHandler(this.btnFiles_Click);
            // 
            // btnFolder
            // 
            this.btnFolder.BackColor = System.Drawing.Color.Turquoise;
            this.btnFolder.Location = new System.Drawing.Point(558, 301);
            this.btnFolder.Name = "btnFolder";
            this.btnFolder.Size = new System.Drawing.Size(122, 60);
            this.btnFolder.TabIndex = 5;
            this.btnFolder.Text = "Click";
            this.btnFolder.UseVisualStyleBackColor = false;
            this.btnFolder.Click += new System.EventHandler(this.btnFolder_Click);
            // 
            // btnBack
            // 
            this.btnBack.BackColor = System.Drawing.Color.MediumSpringGreen;
            this.btnBack.Location = new System.Drawing.Point(375, 405);
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(122, 60);
            this.btnBack.TabIndex = 6;
            this.btnBack.Text = "Back";
            this.btnBack.UseVisualStyleBackColor = false;
            this.btnBack.Click += new System.EventHandler(this.btnBack_Click);
            // 
            // Form2
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(758, 477);
            this.Controls.Add(this.btnBack);
            this.Controls.Add(this.btnFolder);
            this.Controls.Add(this.btnFiles);
            this.Controls.Add(this.labFolder);
            this.Controls.Add(this.labFiles);
            this.Controls.Add(this.btnFile);
            this.Controls.Add(this.labFile);
            this.Font = new System.Drawing.Font("Tahoma", 8F, System.Drawing.FontStyle.Bold);
            this.Name = "Form2";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Huffman Data Compression and DeCompression";
            this.Load += new System.EventHandler(this.Form2_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label labFile;
        private System.Windows.Forms.Button btnFile;
        private System.Windows.Forms.Label labFiles;
        private System.Windows.Forms.Label labFolder;
        private System.Windows.Forms.Button btnFiles;
        private System.Windows.Forms.Button btnFolder;
        private System.Windows.Forms.Button btnBack;
    }
}