using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Lista desplegable con los colores de la app. Por dentro sigue siendo la de Windows, así que el teclado y los
    /// lectores de pantalla funcionan igual; aquí solo se dibuja. El contorno lo pone FieldFrame.
    /// </summary>
    internal sealed class DropList : ComboBox
    {
        private const int TextLeft = 8;
        private const int ArrowWidth = 30;
        private const int MaxShown = 8;
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                                              TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        /// <param name="editable">Si además de elegir se puede escribir.</param>
        public DropList(bool editable)
        {
            DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            Font = Ui.Base;
            ItemHeight = Font.Height;
            IntegralHeight = false; // si se cambiara al abrirla, Windows la crearía de nuevo a mitad del clic y la app se cerraría
            ForeColor = Theme.Current.Text;
            BackColor = Theme.Current.Card;
        }

        private int RowHeight { get { return Font.Height + 10; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.Style |= 0x02000000; // WS_CLIPCHILDREN: al pintar no se tapa la parte donde se escribe
                return p;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ComboParts parts = Parts();
            WindowsTheme.ApplyScrollBars(parts.List);
            if (DropDownStyle == ComboBoxStyle.DropDown)
                SendMessage(parts.Item, 0x00D3, (IntPtr)1, (IntPtr)(TextLeft - 3)); // EM_SETMARGINS: alineado con los demás campos
            ShowEditor();
            Unmark();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            ShowEditor();
        }

        // Desactivado, Windows escribe en un gris que en el modo oscuro casi no se lee. Se oculta y lo escribe la app.
        private void ShowEditor()
        {
            if (!IsHandleCreated) return;
            if (DropDownStyle == ComboBoxStyle.DropDown) ShowWindow(Parts().Item, Enabled ? 5 : 0);
            Invalidate();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Unmark();
        }

        // Al crearla o cambiarla de tamaño, Windows marca todo el texto aunque no se esté en ella. Se quita cuando ha terminado.
        private void Unmark()
        {
            if (!IsHandleCreated || DropDownStyle != ComboBoxStyle.DropDown) return;
            BeginInvoke((Action)(() => { if (!IsDisposed && !Focused) Select(0, 0); }));
        }

        protected override void OnDropDown(EventArgs e)
        {
            SendMessage(Handle, 0x0153, IntPtr.Zero, (IntPtr)RowHeight); // CB_SETITEMHEIGHT: filas más altas que el campo
            DropDownHeight = RowHeight * Math.Min(Math.Max(Items.Count, 1), MaxShown) + 2;
            base.OnDropDown(e);
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if ((e.State & DrawItemState.ComboBoxEdit) != 0)
            {
                PaintField(e.Graphics);
                return;
            }
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var back = new SolidBrush(selected ? Theme.Current.Selection : Theme.Current.Card)) e.Graphics.FillRectangle(back, e.Bounds);
            if (e.Index < 0) return;
            var text = new Rectangle(e.Bounds.X + TextLeft, e.Bounds.Y, e.Bounds.Width - 2 * TextLeft, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, text, Theme.Current.Text, Flags);
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x000F: // WM_PAINT
                    using (Graphics g = Graphics.FromHwnd(Handle)) PaintField(g);
                    ValidateRect(Handle, IntPtr.Zero);
                    return;
                case 0x0318: // WM_PRINTCLIENT, al copiar la ventana como imagen
                    using (Graphics g = Graphics.FromHdc(m.WParam)) PaintField(g);
                    return;
                case 0x0014: // WM_ERASEBKGND: ya se pinta todo de una vez
                    m.Result = (IntPtr)1;
                    return;
            }
            base.WndProc(ref m);
        }

        private void PaintField(Graphics g)
        {
            using (var back = new SolidBrush(BackColor)) g.FillRectangle(back, ClientRectangle);
            if (DropDownStyle == ComboBoxStyle.DropDownList || !Enabled)
                TextRenderer.DrawText(g, Text, Font, new Rectangle(TextLeft, 0, Width - TextLeft - ArrowWidth, Height), Theme.Current.Text, Flags);
            if (Enabled) // sin flecha se ve que no se puede cambiar
                Shapes.Icon(g, "\uE70D", new Rectangle(Width - ArrowWidth, 0, ArrowWidth, Height), Theme.Current.MutedText);
        }

        private ComboParts Parts()
        {
            var parts = new ComboParts { Size = Marshal.SizeOf(typeof(ComboParts)) };
            GetComboBoxInfo(Handle, ref parts);
            return parts;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ComboParts
        {
            public int Size;
            public int ItemLeft, ItemTop, ItemRight, ItemBottom;
            public int ButtonLeft, ButtonTop, ButtonRight, ButtonBottom;
            public int ButtonState;
            public IntPtr Combo, Item, List;
        }

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr combo, ref ComboParts parts);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        private static extern bool ValidateRect(IntPtr window, IntPtr rectangle);
    }
}
