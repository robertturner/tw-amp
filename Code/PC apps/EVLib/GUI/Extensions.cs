using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace EVLibs.GUI
{
    public static class Extensions
    {
        static public void UIThread(this Control form, MethodInvoker code)
        {
            if (form.InvokeRequired)
                form.BeginInvoke(code);
            else
                code.Invoke();
        }
    }
}
