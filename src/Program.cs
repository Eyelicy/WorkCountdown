using System;
using System.Threading;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal static class Program
    {
        private static Mutex instanceMutex;

        [STAThread]
        private static void Main(string[] args)
        {
            bool created;
            instanceMutex = new Mutex(true, "WorkCountdown_SingleInstance_2026", out created);
            if (!created)
            {
                instanceMutex.Dispose();
                instanceMutex = null;
                return;
            }

            try
            {
                UpdateService.CleanupOldFiles();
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
            finally
            {
                ReleaseInstanceMutex();
            }
        }

        internal static void ReleaseInstanceMutex()
        {
            Mutex mutex = instanceMutex;
            instanceMutex = null;
            if (mutex == null) return;
            try
            {
                mutex.ReleaseMutex();
            }
            catch
            {
            }
            try
            {
                mutex.Dispose();
            }
            catch
            {
            }
        }
    }
}
