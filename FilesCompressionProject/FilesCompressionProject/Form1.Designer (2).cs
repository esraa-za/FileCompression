namespace FilesCompressionProject
{
    partial class Form1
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
            this.labStart = new System.Windows.Forms.Label();
            this.radioHuffman = new System.Windows.Forms.RadioButton();
            this.radioShannon = new System.Windows.Forms.RadioButton();
            this.btnStart = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // labStart
            // 
            this.labStart.AutoSize = true;
            this.labStart.Font = new System.Drawing.Font("Tahoma", 11F, System.Drawing.FontStyle.Bold);
            this.labStart.ForeColor = System.Drawing.Color.Turquoise;
            this.labStart.Location = new System.Drawing.Point(200, 50);
            this.labStart.Name = "labStart";
            this.labStart.Size = new System.Drawing.Size(410, 23);
            this.labStart.TabIndex = 0;
            this.labStart.Text = "Which Algorithm Do You Want To Apply ?";
            // 
            // radioHuffman
            // 
            this.radioHuffman.AutoSize = true;
            this.radioHuffman.Font = new System.Drawing.Font("Tahoma", 10F, System.Drawing.FontStyle.Bold);
            this.radioHuffman.ForeColor = System.Drawing.Color.HotPink;
            this.radioHuffman.Location = new System.Drawing.Point(151, 186);
            this.radioHuffman.Name = "radioHuffman";
            this.radioHuffman.Size = new System.Drawing.Size(196, 25);
            this.radioHuffman.TabIndex = 1;
            this.radioHuffman.TabStop = true;
            this.radioHuffman.Text = "Huffman Algorithm";
            this.radioHuffman.UseVisualStyleBackColor = true;
            // 
            // radioShannon
            // 
            this.radioShannon.AutoSize = true;
            this.radioShannon.Font = new System.Drawing.Font("Tahoma", 10F, System.Drawing.FontStyle.Bold);
            this.radioShannon.ForeColor = System.Drawing.Color.HotPink;
            this.radioShannon.Location = new System.Drawing.Point(151, 276);
            this.radioShannon.Name = "radioShannon";
            this.radioShannon.Size = new System.Drawing.Size(244, 25);
            this.radioShannon.TabIndex = 2;
            this.radioShannon.TabStop = true;
            this.radioShannon.Text = "Shannon Fano Algorithm";
            this.radioShannon.UseVisualStyleBackColor = true;
            // 
            // btnStart
            // 
            this.btnStart.BackColor = System.Drawing.Color.Turquoise;
            this.btnStart.Location = new System.Drawing.Point(603, 340);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(115, 58);
            this.btnStart.TabIndex = 3;
            this.btnStart.Text = "Apply";
            this.btnStart.UseVisualStyleBackColor = false;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(792, 432);
            this.Controls.Add(this.btnStart);
            this.Controls.Add(this.radioShannon);
            this.Controls.Add(this.radioHuffman);
            this.Controls.Add(this.labStart);
            this.Font = new System.Drawing.Font("Tahoma", 8F, System.Drawing.FontStyle.Bold);
            this.Name = "Form1";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Data Compression and DeCompression";
            this.Load += new System.EventHandler(this.Form1_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label labStart;
        private System.Windows.Forms.RadioButton radioHuffman;
        private System.Windows.Forms.RadioButton radioShannon;
        private System.Windows.Forms.Button btnStart;
    }
}

