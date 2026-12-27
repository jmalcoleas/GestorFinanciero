using System;
using System.Drawing;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    internal static class Ui
    {
        public static readonly Font Base = new Font("Segoe UI", 10f);
        public static readonly Font Strong = new Font("Segoe UI Semibold", 10f);
        public static readonly Font Small = new Font("Segoe UI", 9f);
        public static readonly Font CardFigure = new Font("Segoe UI Semibold", 13f);
        public static readonly Font Title = new Font("Segoe UI Semibold", 15f);
        public static readonly Font MainFigure = new Font("Segoe UI Semibold", 24f);

        /// <summary>Icono del ejecutable, para la barra de título y la barra de tareas.</summary>
        public static readonly Icon AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        /// <summary>Aspecto común de todos los cuadros.</summary>
        public static void SetUpDialog(Form f)
        {
            f.Font = Base;
            f.BackColor = Theme.Current.Card;
            f.ForeColor = Theme.Current.Text;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.StartPosition = FormStartPosition.CenterParent;
            f.MaximizeBox = f.MinimizeBox = f.ShowInTaskbar = false;
            f.AutoSize = true;
            f.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        }

        /// <summary>Texto de ayuda que pasa a la línea siguiente al llegar al ancho indicado.</summary>
        public static Label Paragraph(string text, Color color, int width)
        {
            return new Label { Text = text, AutoSize = true, MaximumSize = new Size(width, 0), ForeColor = color, Margin = new Padding(3, 8, 3, 8) };
        }

        /// <summary>El botón más importante. Uno por pantalla o cuadro.</summary>
        public static Button PrimaryButton(string text)
        {
            return new AppButton(ButtonKind.Primary, text);
        }

        public static Button SecondaryButton(string text)
        {
            return new AppButton(ButtonKind.Secondary, text);
        }

        /// <summary>Solo texto, para acciones menores.</summary>
        public static Button TextButton(string text)
        {
            return new AppButton(ButtonKind.Text, text);
        }

        /// <summary>Para eliminar, siempre con confirmación, y para cerrar sesión.</summary>
        public static Button DangerButton(string text)
        {
            return new AppButton(ButtonKind.Danger, text);
        }

        /// <summary>Lee un saldo de partida. Si no es un número de 0 o más, lo explica debajo del campo.</summary>
        public static bool ReadBalance(FormGrid grid, TextBox box, out decimal value)
        {
            if (Money.TryParse(box.Text, out value) && value >= 0 && value <= Money.Max) return true;
            grid.ShowError(box, "Escribe un número de 0 o más, por ejemplo 1500,00.");
            return false;
        }

        /// <summary>Barra inferior de botones alineados a la derecha.</summary>
        public static FlowLayoutPanel ButtonBar(params Button[] buttons)
        {
            var p = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(12, 8, 12, 12)
            };
            foreach (Button b in buttons) p.Controls.Add(b);
            return p;
        }

        /// <summary>Tarjeta con una etiqueta pequeña y la cifra debajo.</summary>
        public static Control Card(string caption, Label value, Color color)
        {
            var card = new CardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 8, 12, 8),
                Padding = new Padding(16, 12, 8, 12)
            };
            value.Dock = DockStyle.Fill;
            value.Font = CardFigure;
            value.ForeColor = color;
            value.TextAlign = ContentAlignment.MiddleLeft;
            var cap = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 20,
                Font = Small,
                ForeColor = Theme.Current.MutedText
            };
            card.Controls.Add(value);
            card.Controls.Add(cap);
            return card;
        }

        public static FlowLayoutPanel Toolbar(params Button[] buttons)
        {
            var p = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(4, 6, 4, 6)
            };
            p.Controls.AddRange(buttons);
            return p;
        }

        public static DataGridView NewGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Theme.Current.Card,
                GridColor = Theme.Current.Line,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                RowTemplate = { Height = 36 }
            };
            DataGridViewCellStyle header = g.ColumnHeadersDefaultCellStyle;
            header.Font = Small;
            header.BackColor = header.SelectionBackColor = Theme.Current.Card;
            header.ForeColor = header.SelectionForeColor = Theme.Current.MutedText;
            g.DefaultCellStyle.BackColor = Theme.Current.Card;
            g.DefaultCellStyle.ForeColor = g.DefaultCellStyle.SelectionForeColor = Theme.Current.Text;
            g.DefaultCellStyle.SelectionBackColor = Theme.Current.Selection;
            g.ColumnHeadersHeight = 32;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.CellPainting += PaintCell;
            return g;
        }

        public static void AddGridColumns(DataGridView g, params string[] headers)
        {
            foreach (string h in headers)
            {
                var col = new DataGridViewTextBoxColumn { HeaderText = h, SortMode = DataGridViewColumnSortMode.NotSortable };
                bool numeric = h == "Presupuesto" || h == "Gastado" || h == "Restante" || h == "Uso" || h == "Importe" || h == "A ahorros";
                if (numeric) col.DefaultCellStyle.Alignment = col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                if (h == "Estado") col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                if (h == "Descripción" || h == "Destino") col.FillWeight = 160;
                g.Columns.Add(col);
            }
        }

        /// <summary>Muestra el texto de una celda como etiqueta de estado, con fondo Bien, Aviso o Mal.</summary>
        public static void SetTag(DataGridViewCell cell, Color color)
        {
            cell.Tag = color;
        }

        private static void PaintCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var g = (DataGridView)sender;
            if (e.ColumnIndex < 0) return;
            if (e.RowIndex < 0)
            {
                // Una línea fina también debajo de los títulos, sin líneas verticales.
                e.Paint(e.ClipBounds, DataGridViewPaintParts.All);
                using (var pen = new Pen(Theme.Current.Line))
                    e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                e.Handled = true;
                return;
            }

            object tag = g.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag;
            if (!(tag is Color)) return;
            e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground & ~DataGridViewPaintParts.Focus);
            Rectangle pill = Rectangle.Inflate(e.CellBounds, -8, -7);
            Shapes.Fill(e.Graphics, pill, 5, (Color)tag);
            TextRenderer.DrawText(e.Graphics, Convert.ToString(e.FormattedValue), Small, pill, Theme.Current.TagText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            e.Handled = true;
        }

        /// <summary>Color del texto de una celda, que se mantiene al elegir la fila.</summary>
        public static void ColorText(DataGridViewCell cell, Color color)
        {
            cell.Style.ForeColor = cell.Style.SelectionForeColor = color;
        }

        public static void Warn(IWin32Window owner, string message)
        {
            Inform(owner, "Revisa los datos", message);
        }

        /// <summary>Aviso con un solo botón.</summary>
        public static void Inform(IWin32Window owner, string title, string message)
        {
            ShowNotice(owner, new NoticeDialog(title, message, "Entendido", null, false));
        }

        /// <summary>Pregunta antes de hacer algo. Los botones dicen lo que hacen.</summary>
        /// <param name="danger">Si borra o sustituye algo: Intro no lo confirma.</param>
        public static bool Confirm(IWin32Window owner, string title, string message, string action, bool danger, string cancel = "Cancelar")
        {
            return ShowNotice(owner, new NoticeDialog(title, message, action, cancel, danger));
        }

        private static bool ShowNotice(IWin32Window owner, NoticeDialog dialog)
        {
            using (dialog)
            {
                var window = owner as Control;
                if (owner == null || window != null && !window.Visible) // un cuadro que falla antes de llegar a verse
                    dialog.StartPosition = FormStartPosition.CenterScreen;
                if (owner == null) // aún no hay ninguna ventana de la app detrás
                {
                    dialog.ShowInTaskbar = true;
                    dialog.Icon = AppIcon;
                }
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        /// <summary>Ejecuta una acción mostrando un aviso claro si falla, en vez de cerrar la aplicación.</summary>
        public static bool Guard(IWin32Window owner, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (UserException ex)
            {
                Warn(owner, ex.Message);
                return false;
            }
            catch (Exception ex)
            {
                AppLog.Error("Acción de pantalla", ex);
                ShowError(owner, ex);
                return false;
            }
        }

        public static void ShowError(IWin32Window owner, Exception ex)
        {
            string message = ErrorMessages.For(ex);
            try
            {
                Inform(owner, "Gestor Financiero", message);
            }
            catch (Exception failure)
            {
                // Si falla hasta el aviso propio, el de Windows es el último recurso para no quedarse callado.
                AppLog.Error("Mostrar un aviso", failure);
                MessageBox.Show(message, "Gestor Financiero", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
