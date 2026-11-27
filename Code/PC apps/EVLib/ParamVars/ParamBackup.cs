using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace EVLibs.ParamVars
{
    public class ParamBackup
    {
        /// <summary>
        /// Structured 
        /// </summary>
        protected XmlDocument doc;

        public ParamBackup(XmlDocument doc)
        {
            this.doc = doc;
        }

        public byte[] Versions
        {
            get
            {
                XmlNode root = this.doc.DocumentElement;



                return null;
            }
        }
    }
}
