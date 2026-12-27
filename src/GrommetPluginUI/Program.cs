namespace GrommetPlugin
{
    using System;
    using System.Windows.Forms;

    /// <summary>
    /// Точка входа графического приложения плагина.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Главная точка входа для приложения.
        /// </summary>
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
