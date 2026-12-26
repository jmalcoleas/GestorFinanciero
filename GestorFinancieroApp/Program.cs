using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.UI;

namespace GestorFinancieroApp
{
    internal static class Program
    {
        /// <summary>
        /// Punto de entrada principal para la aplicación.
        /// </summary>
        [STAThread]
        static void Main()
        {
            CultureInfo.DefaultThreadCurrentCulture = Money.Es;
            CultureInfo.DefaultThreadCurrentUICulture = Money.Es;
            Thread.CurrentThread.CurrentCulture = Money.Es;
            Thread.CurrentThread.CurrentUICulture = Money.Es;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Última red: un error no previsto se apunta y se explica, sin cerrar la aplicación si es posible.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                AppLog.Error("Error no previsto", e.Exception);
                Ui.ShowError(null, e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                if (ex != null) AppLog.Error("Error no previsto que cierra la aplicación", ex);
            };

            if (!PrepareData()) return;

            // Bucle sesión: login -> ventana principal -> (cerrar sesión) -> login.
            while (true)
            {
                User user;
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                    user = login.User;
                }

                using (var main = new MainForm(user))
                {
                    Application.Run(main);
                    if (!main.LoggedOut) return;
                }
            }
        }

        /// <summary>Abre los datos. Si el archivo está dañado, ofrece recuperar una copia de seguridad.</summary>
        private static bool PrepareData()
        {
            while (true)
            {
                try
                {
                    Db.Initialize();
                    return true;
                }
                catch (Exception ex)
                {
                    AppLog.Error("Preparar los datos", ex);
                    if (!ErrorMessages.IsDamagedFile(ex))
                    {
                        Ui.ShowError(null, ex);
                        return false;
                    }
                    if (MessageBox.Show("El archivo de datos está dañado y no se puede abrir.\n\n" +
                                        "¿Quieres recuperar una copia de seguridad? El archivo actual no se borrará: " +
                                        "se guardará en datos\\copias.",
                            "Gestor Financiero", MessageBoxButtons.YesNo, MessageBoxIcon.Error) != DialogResult.Yes)
                        return false;
                    if (!BackupDialog.ChooseAndRestore(null)) return false;
                }
            }
        }
    }
}
