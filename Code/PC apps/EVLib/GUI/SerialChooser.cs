using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;
using System.IO.Ports;

namespace EVLibs.GUI
{
    public partial class SerialChooser : UserControl, IDisposable
    {
        private SerialPort _port = null;

        public SerialChooser()
        {
            InitializeComponent();
            Scan();
        }

        void Scan()
        {
            this.listBoxPorts.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            Array.Sort(ports);
            this.listBoxPorts.Items.AddRange(ports);
            if (this.listBoxPorts.Items.Count > 0)
                this.listBoxPorts.SelectedIndex = 0;
        }

        public delegate void PortOpenedHandler(SerialPort port);

        public event PortOpenedHandler SerialPortOpened;

        public string PortName { get { return (this.listBoxPorts.SelectedIndex < 0) ? null : this.listBoxPorts.SelectedItem as string; } }

        private void buttonConnect_Click(object sender, EventArgs e)
        {
            if (_port == null)
            {
                ClosePort();
                try
                {
                    _port = new SerialPort(this.listBoxPorts.SelectedItem as string, (int)this.numericUpDownBaud.Value);
                    _port.Open();
                }
                catch
                {
                    MessageBox.Show("Couldn't open serial port", "Error");
                    ClosePort();
                    return;
                    //Dispose();
                }
                this.buttonConnect.Text = "Close Port";
                if (this.SerialPortOpened != null)
                    this.SerialPortOpened(_port);
            }
            else
            {
                this.buttonConnect.Text = "Open Port";
                ClosePort();
            }
        }

        private void ClosePort()
        {
            if (_port != null)
            {
                _port.Close();
                _port.Dispose();
                _port = null;
            }
        }

        public new void Dispose()
        {
            ClosePort();
            base.Dispose();
        }

        public SerialPort SerialPort { get { return _port; } }

        private void listBoxPorts_DoubleClick(object sender, EventArgs e)
        {
            Scan();
        }
    }
}
