using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace TWAmpLibs
{
    public class TWConfig
    {

        public static bool ReadString(string name, out string val)
        {
            RegistryKey key = Registry.LocalMachine.OpenSubKey("SOFTWARE\\TWAmp");
            val = null;
            if (key == null)
            {
                return false;
            }
            else
            {
                try
                {
                    object v = key.GetValue(name);
                    val = v as string;
                    return true;
                }
                catch (Exception e)
                {
                    return false;
                }
            }
        }

        public static bool WriteString(string name, string value)
        {
            RegistryKey key = Registry.LocalMachine.OpenSubKey("SOFTWARE\\TWAmp", true);
            if (key == null)
            {
                return false;
            }
            else
            {
                try
                {
                    key.SetValue(name, value);
                    return true;
                }
                catch (Exception e)
                {
                    return false;
                }
            }
        }

        public static bool ReadInt(string name, out int val)
        {
            RegistryKey key = Registry.LocalMachine.OpenSubKey("SOFTWARE\\TWAmp");
            val = 0;
            if (key == null)
            {
                return false;
            }
            else
            {
                try
                {
                    object v = key.GetValue(name);
                    if (v.GetType() != typeof(int))
                        return false;
                    val = (int)v;
                    return true;
                }
                catch (Exception e)
                {
                    return false;
                }
            }
        }

        public static bool WriteInt(string name, int value)
        {
            RegistryKey key = Registry.LocalMachine.OpenSubKey("SOFTWARE\\TWAmp", true);
            if (key == null)
            {
                return false;
            }
            else
            {
                try
                {
                    key.SetValue(name, value);
                    return true;
                }
                catch (Exception e)
                {
                    return false;
                }
            }
        }
    }
}
