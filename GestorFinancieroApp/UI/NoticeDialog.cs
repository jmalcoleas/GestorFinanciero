using System;
using System.Drawing;
using System.Windows.Forms;

namespace GestorFinancieroApp.UI
{
    /// <summary>Aviso o pregunta de la app, con el aspecto del tema. Se abre con Ui.Inform, Ui.Warn o Ui.Confirm.</summary>
    internal sealed class NoticeDialog : Form
    {
        private const int TextWidth = 420;

        /// <param name="action">Botón que acepta, con lo que hace.</param>
        /// <param name="cancel">Botón que no hace nada, o null si solo es un aviso.</param>
        /// <param name="danger">Si la acción borra o sustituye algo: Intro no la confirma.</param>
        public NoticeDialog(string title, string message, string action, string cancel, bool danger)
        {
            Text = title;
            Ui.SetUpDialog(this);
            AccessibleDescription = message; // para que el lector de pantalla lea también el mensaje

            var accept = danger ? Ui.DangerButton(action) : Ui.PrimaryButton(action);
            accept.DialogResult = DialogResult.OK;

            var content = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(16, 16, 16, 8) };
            content.Controls.Add(new MessageText(message, TextWidth) { Margin = Padding.Empty });
            Controls.Add(content);

            if (cancel == null)
            {
                Controls.Add(Ui.ButtonBar(accept));
                AcceptButton = CancelButton = accept;
                ActiveControl = accept;
                return;
            }

            var reject = Ui.SecondaryButton(cancel);
            reject.DialogResult = DialogResult.Cancel;
            Controls.Add(Ui.ButtonBar(accept, reject));
            AcceptButton = danger ? reject : accept;
            CancelButton = reject;
            ActiveControl = danger ? reject : accept;
        }

        /// <summary>Texto que parte también las palabras largas, como las rutas de los archivos, para que nada se corte.</summary>
        private sealed class MessageText : Control
        {
            private const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;
            private readonly int _width;

            public MessageText(string text, int width)
            {
                _width = width;
                SetStyle(ControlStyles.Selectable, false);
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
                TabStop = false;
                AutoSize = true;
                AccessibleRole = AccessibleRole.StaticText;
                Text = text;
            }

            public override Size GetPreferredSize(Size proposedSize)
            {
                return new Size(_width, TextRenderer.MeasureText(Text, Font, new Size(_width, int.MaxValue), Flags).Height);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, Flags);
            }
        }
    }
}
