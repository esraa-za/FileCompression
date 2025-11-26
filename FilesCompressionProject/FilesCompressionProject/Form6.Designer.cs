namespace FilesCompressionProject
{
    partial class Form6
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
            this.labExtract = new System.Windows.Forms.Label();
            this.comboBoxExtract = new System.Windows.Forms.ComboBox();
            this.btnExtract = new System.Windows.Forms.Button();
            this.button1 = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // labExtract
            // 
            this.labExtract.AutoSize = true;
            this.labExtract.Font = new System.Drawing.Font("Tahoma", 10F, System.Drawing.FontStyle.Bold);
            this.labExtract.ForeColor = System.Drawing.Color.Turquoise;
            this.labExtract.Location = new System.Drawing.Point(27, 101);
            this.labExtract.Name = "labExtract";
            this.labExtract.Size = new System.Drawing.Size(204, 21);
            this.labExtract.TabIndex = 0;
            this.labExtract.Text = "Choose File To Extract ";
            // 
            // comboBoxExtract
            // 
            this.comboBoxExtract.FormattingEnabled = true;
            this.comboBoxExtract.Location = new System.Drawing.Point(252, 102);
            this.comboBoxExtract.Name = "comboBoxExtract";
            this.comboBoxExtract.Size = new System.Drawing.Size(462, 24);
            this.comboBoxExtract.TabIndex = 1;
            // 
            // btnExtract
            // 
            this.btnExtract.BackColor = System.Drawing.Color.Turquoise;
            this.btnExtract.ForeColor = System.Drawing.Color.Black;
            this.btnExtract.Location = new System.Drawing.Point(351, 220);
            this.btnExtract.Name = "btnExtract";
            this.btnExtract.Size = new System.Drawing.Size(106, 51);
            this.btnExtract.TabIndex = 2;
            this.btnExtract.Text = "Extract";
            this.btnExtract.UseVisualStyleBackColor = false;
            this.btnExtract.Click += new System.EventHandler(this.btnExtract_Click);
            // 
            // button1
            // 
            this.button1.BackColor = System.Drawing.Color.MediumSpringGreen;
            this.button1.ForeColor = System.Drawing.Color.Black;
            this.button1.Location = new System.Drawing.Point(608, 338);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(106, 51);
            this.button1.TabIndex = 3;
            this.button1.Text = "Back";
            this.button1.UseVisualStyleBackColor = false;
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // Form6
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(765, 425);
            this.Controls.Add(this.button1);
            this.Controls.Add(this.btnExtract);
            this.Controls.Add(this.comboBoxExtract);
            this.Controls.Add(this.labExtract);
            this.Font = new System.Drawing.Font("Tahoma", 8F, System.Drawing.FontStyle.Bold);
            this.Name = "Form6";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Extract File";
            this.Load += new System.EventHandler(this.Form6_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label labExtract;
        private System.Windows.Forms.ComboBox comboBoxExtract;
        private System.Windows.Forms.Button btnExtract;
        private System.Windows.Forms.Button button1;
    }
}