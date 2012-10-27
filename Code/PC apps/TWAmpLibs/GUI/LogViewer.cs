using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace TWAmpLibs.GUI
{
    public partial class LogViewer : Form
    {
        public LogViewer()
        {
            InitializeComponent();
        }

        public string[] Lines
        {
            get { return textBoxLog.Lines; }
            set { textBoxLog.Lines = value; }
        }

        public void AppendText(string text)
        {
            textBoxLog.AppendText(text + @"
");
        }

        private void buttonClear_Click(object sender, EventArgs e)
        {
            textBoxLog.Clear();
        }
    }
}
