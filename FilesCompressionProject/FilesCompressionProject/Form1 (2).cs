using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FilesCompressionProject
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            // تحديد الخوارزمية المختارة
            string selectedAlgorithm = null;
            if (radioHuffman.Checked)
            {
                Form2 f2 = new Form2();
                f2.Show();
                this.Hide();
            }
            else if (radioShannon.Checked)
            {
                Form7 f2 = new Form7();
                f2.Show();
                this.Hide();
            }
            else
            {
                MessageBox.Show("Please Choose Alogrithm To Compression !", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

        }
    }
}
