using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TWAmpLibs.CommsService
{
    public interface IServConfig
    {

        int Baud { get; set; }

        string CommPort { get; set; }

        bool Log { get; set; }
        bool LogVerbose { get; set; }
    }
}
