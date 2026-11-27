using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using EVLibs.ParamVars;

namespace EVLibs.GUI
{
    public abstract partial class SdiBrowserBase : Form
    {
        protected SdiMgr _sdiMgr;

        public SdiBrowserBase(SdiMgr sdiMgr)
        {
            _sdiMgr = sdiMgr;
            InitializeComponent();
        }

        private void buttonReadAll_Click(object sender, EventArgs e)
        {
            ReadAllPressed();
        }

        protected abstract void ReadAllPressed();

        private void SdiBrowserBase_Load(object sender, EventArgs e)
        {
            //ReadAllPressed();
        }
    }
}
