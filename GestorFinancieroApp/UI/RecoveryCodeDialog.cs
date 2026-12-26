using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Muestra un código de recuperación nuevo. Solo se guarda cuando el usuario confirma que lo ha apuntado:
    /// si lo deja para más tarde o la aplicación se cierra, ese código no vale y la próxima vez saldrá otro.
    /// </summary>
    internal sealed class RecoveryCodeDialog : Form
    {
        private const int TextWidth = 440;

        private readonly int _userId;
        private readonly string _code;
        private readonly Button _copy = Ui.SecondaryButton("Copiar");

        public RecoveryCodeDialog(int userId, string code)
        {
            _userId = userId;
            _code = code;

            Text = "Tu código de recuperación";
            Font = Ui.Base;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var box = new CodeBox
            {
                Text = code,
                ReadOnly = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Center,
                Width = TextWidth,
                Margin = new Padding(3, 8, 3, 8)
            };

            var body = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(16, 12, 16, 4)
            };
            body.Controls.Add(Paragraph("Sirve para volver a entrar si olvidas tu correo o tu contraseña.", SystemColors.ControlText));
            body.Controls.Add(box);
            body.Controls.Add(_copy);
            body.Controls.Add(Paragraph("Guárdalo fuera de este ordenador, por ejemplo en un papel. No volverá a mostrarse, " +
                                        "y quien lo tenga puede entrar en tu cuenta.", SystemColors.ControlText));
            body.Controls.Add(Paragraph("Si pierdes la contraseña y también el código, no podrás recuperar la cuenta.", Indicator.Bad));
            body.Controls.Add(Paragraph("Si lo dejas para más tarde, este código no valdrá y te daremos otro la próxima vez que entres.",
                Indicator.Muted));

            var saved = Ui.PrimaryButton("Ya lo he guardado");
            var later = Ui.SecondaryButton("Más tarde");
            saved.Click += (s, e) => Save();
            later.DialogResult = DialogResult.Cancel;
            _copy.Click += (s, e) => Ui.Guard(this, CopyCode);
            box.Copying = () => Ui.Guard(this, CopyCode);

            Controls.Add(body);
            Controls.Add(Ui.ButtonBar(saved, later));
            CancelButton = later;
            // Sin AcceptButton a propósito: el Intro con el que se entra no debe confirmar algo que no se ha leído.
            ActiveControl = box;
            box.Select(0, 0); // que no salga todo el código marcado al abrir
        }

        private static Label Paragraph(string text, Color color)
        {
            return new Label { Text = text, AutoSize = true, MaximumSize = new Size(TextWidth, 0), ForeColor = color, Margin = new Padding(3, 8, 3, 8) };
        }

        private void CopyCode()
        {
            var data = new DataObject();
            data.SetText(_code);
            // Pide a Windows que no lo deje en el historial del portapapeles ni lo envíe a otros equipos.
            data.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
            try
            {
                Clipboard.SetDataObject(data, true);
            }
            catch (ExternalException ex)
            {
                throw new UserException("No se ha podido copiar. Vuelve a probar o apunta el código a mano.", ex);
            }
            _copy.Text = "Copiado";
        }

        private void Save()
        {
            bool saved = false;
            Cursor.Current = Cursors.WaitCursor;
            bool ok = Ui.Guard(this, () => saved = Repository.SaveRecoveryCode(_userId, _code, false));
            Cursor.Current = Cursors.Default;
            if (!ok) return;
            if (!saved)
                Ui.Warn(this, "Esta cuenta ya tiene un código, guardado desde otra ventana.\n" +
                              "El que ves aquí no vale. Conserva el anterior.");
            DialogResult = saved ? DialogResult.OK : DialogResult.Cancel;
        }

        /// <summary>Con Ctrl+C o el menú del botón derecho se copia igual que con el botón Copiar.</summary>
        private sealed class CodeBox : TextBox
        {
            private const int WmCut = 0x0300;
            private const int WmCopy = 0x0301;

            public Action Copying;

            protected override void WndProc(ref Message m)
            {
                if ((m.Msg == WmCopy || m.Msg == WmCut) && Copying != null) Copying();
                else base.WndProc(ref m);
            }
        }
    }
}
