using System;
using System.Drawing;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>Hacer y recuperar copias de seguridad.</summary>
    internal sealed class BackupDialog : Form
    {
        private const string Filter = "Copia de Gestor Financiero (*.db)|*.db";
        private const int TextWidth = 440;

        /// <summary>True si se han sustituido los datos y hay que volver a entrar.</summary>
        public bool Restored { get; private set; }

        public BackupDialog()
        {
            Text = "Copias de seguridad";
            Font = Ui.Base;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var create = Ui.PrimaryButton("Hacer una copia");
            var restore = Ui.SecondaryButton("Recuperar una copia");
            var close = Ui.SecondaryButton("Cerrar");
            create.Click += (s, e) => CreateBackup();
            restore.Click += (s, e) =>
            {
                if (!ChooseAndRestore(this)) return;
                Restored = true;
                Close();
            };
            close.DialogResult = DialogResult.Cancel;

            var body = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(16, 12, 16, 4)
            };
            body.Controls.Add(Ui.Paragraph("Guarda todos los datos en un archivo. Conviene hacerlo de vez en cuando y dejarlo " +
                                        "fuera de este ordenador, por ejemplo en un USB.", Indicator.Muted, TextWidth));
            body.Controls.Add(create);
            body.Controls.Add(Ui.Paragraph("La copia no va cifrada: quien tenga el archivo puede leer tus cuentas. " +
                                        "Guárdala en un sitio de confianza.", Indicator.Muted, TextWidth));
            body.Controls.Add(new Label { AutoSize = false, Width = TextWidth, Height = 1, BackColor = Color.Gainsboro, Margin = new Padding(3, 12, 3, 12) });
            body.Controls.Add(Ui.Paragraph("Sustituye los datos actuales de todas las cuentas por los de una copia. " +
                                        "Los actuales se guardan antes, por si te arrepientes.", Indicator.Muted, TextWidth));
            body.Controls.Add(restore);

            Controls.Add(body);
            Controls.Add(Ui.ButtonBar(close));
            CancelButton = close;
        }

        private void CreateBackup()
        {
            using (var dlg = new SaveFileDialog
            {
                Title = "Guardar la copia de seguridad",
                Filter = Filter,
                DefaultExt = "db",
                FileName = Backups.SuggestedFileName(DateTime.Today),
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (Ui.Guard(this, () => Backups.Create(dlg.FileName)))
                    MessageBox.Show(this, "Copia guardada y comprobada en:\n\n" + dlg.FileName, "Copias de seguridad",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>Pide el archivo, confirma y recupera. Devuelve true si los datos se han sustituido.</summary>
        public static bool ChooseAndRestore(IWin32Window owner)
        {
            using (var dlg = new OpenFileDialog
            {
                Title = "Elegir la copia que quieres recuperar",
                Filter = Filter,
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            })
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK) return false;
                if (MessageBox.Show(owner,
                        "Se sustituirán los datos actuales de TODAS las cuentas por los de esta copia:\n\n" + dlg.FileName +
                        "\n\nLo que hayas apuntado después de hacerla dejará de verse. Los datos actuales se guardarán en datos\\copias." +
                        "\n\nDespués tendrás que entrar con el correo y la contraseña que tenías en esa copia. " +
                        "Valdrá el código de recuperación que tuvieras en esa copia. Si después creaste otro, ese dejará de valer. ¿Continuar?",
                        "Recuperar una copia", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) != DialogResult.Yes) return false;

                string saved = null;
                if (!Ui.Guard(owner, () => saved = Backups.Restore(dlg.FileName))) return false;
                MessageBox.Show(owner, "Copia recuperada." +
                                       (saved == null ? "" : "\n\nLos datos que había están en:\n" + saved),
                    "Recuperar una copia", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }
        }
    }
}
