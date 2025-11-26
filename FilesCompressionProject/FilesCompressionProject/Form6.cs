using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace FilesCompressionProject
{
    public partial class Form6 : Form
    {
        private Form parentForm;
        public string SelectedFileName { get; private set; }
        public Form6(List<string> fileNames, Form parent)
        {
            InitializeComponent();
            comboBoxExtract.DataSource = fileNames;
            parentForm = parent;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
            if (parentForm != null)
            {
                parentForm.Show();
            }

        }

        private void Form6_Load(object sender, EventArgs e)
        {

        }

        private void btnExtract_Click(object sender, EventArgs e)
        {

            if (comboBoxExtract.SelectedItem != null)
            {
                SelectedFileName = comboBoxExtract.SelectedItem.ToString();
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show("Please Choose File !", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
