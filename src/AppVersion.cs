using System;
using System.Reflection;

namespace WorkCountdown
{
    internal static class AppVersion
    {
        private static readonly string current = ReadVersion();

        public static string Current
        {
            get { return current; }
        }

        private static string ReadVersion()
        {
            try
            {
                object[] attributes = typeof(AppVersion).Assembly.GetCustomAttributes(
                    typeof(AssemblyInformationalVersionAttribute), false);
                if (attributes != null && attributes.Length > 0)
                {
                    string value = ((AssemblyInformationalVersionAttribute)attributes[0]).InformationalVersion;
                    if (!string.IsNullOrEmpty(value)) return value.Trim().TrimStart('v', 'V');
                }
            }
            catch
            {
            }
            return "1.0.0";
        }
    }
}
