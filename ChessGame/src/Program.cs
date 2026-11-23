using System;
using Application = System.Windows.Forms.Application;

namespace ChessGame
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // .NET 8: ApplicationConfiguration.Initialize() генерируется, но вызов вручную тоже работает
            try { typeof(Application).GetMethod("Initialize", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)?.Invoke(null, null); }
            catch { /* не критично */ }
            Application.Run(new MainForm());
        }
    }
}
