using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;
using EVLibs.Transports;
using FTD2XX_NET;

namespace EVLibs.GUI
{
    public partial class FTDIChooser : UserControl
    {
        FTDI ftdi = new FTDI();

        public FTDIChooser()
        {
            InitializeComponent();
            Scan();
        }

        private void Scan()
        {
            this.listBoxDevice.Items.Clear();
            uint count = 0;
            ftdi.GetNumberOfDevices(ref count);
            FTDI.FT_DEVICE_INFO_NODE[] infos = new FTDI.FT_DEVICE_INFO_NODE[count];
            ftdi.GetDeviceList(infos);
            if (count == 0)
            {
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    this.listBoxDevice.Items.Add(new FtdiDesc(
                        infos[i].Description + " , index " + i.ToString() + ", id " + infos[i].LocId.ToString(),
                        i));
                }
                this.listBoxDevice.SelectedIndex = 0;
            }
        }

        private class FtdiDesc
        {
            string desc;
            public int Index;
            public override string ToString() { return desc; }
            public FtdiDesc(string desc, int index) { this.desc = desc; Index = index; }
        }

        public int SelectedDeviceIndex 
        { 
            get 
            {
                if (this.listBoxDevice.SelectedIndex < 0)
                    return -1;
                return (int)((FtdiDesc)this.listBoxDevice.SelectedItem).Index; 
            } 
        }

        private void listBoxDevice_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void listBoxDevice_DoubleClick(object sender, EventArgs e)
        {
            Scan();
        }
    }
}
