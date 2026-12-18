using System;

namespace _BLX.Lib.UnityCLI
{
    public class CommandLineManager
    {
        public static string GetCommandLineParameter(string command)
        {
            return _parseArgs(command);
        }

        private static string _parseArgs(string command)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].ToLower().Equals(command.ToLower()))
                {
                    string value = "";
                    if(args.Length > i + 1)
                        value = args[i + 1];

                    return value;
                }
            }

            return null;
        }
    }
}