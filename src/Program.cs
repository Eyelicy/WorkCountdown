using System;
using System.Threading;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool created;
            using (Mutex mutex = new Mutex(true, "WorkCountdown_SingleInstance_2026", out created))
            {
                if (!created) return;

                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Theme.Init();

                bool startupArg = false;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].ToLowerInvariant() == "--startup") startupArg = true;
                }

                Config cfg = Config.Load();
                TrayApp app = new TrayApp(cfg, !startupArg);
                Application.Run(app);
            }
        }
    }
}
