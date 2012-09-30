using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TWAmpLibs.CommsService;

namespace CommsServer
{
    class Program
    {

        static void Main(string[] args)
        {
            TWServer server = new TWServer();

            Console.WriteLine("Starting Server...");

            server.Start();

            Console.WriteLine("Service is running. Press <ENTER> to exit.");
            Console.ReadLine();

            server.Close();
        }
    }
}
