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

        public static TableLayoutPanel NewFormGrid(int minInputWidth)
        {
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 2,
                Padding = new Padding(16, 16, 16, 8)
            };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, minInputWidth));
            return t;
        }

        public static Label AddRow(TableLayoutPanel t, string label, Control input)
        {
            int row = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var l = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 14, 8) };
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            input.Margin = new Padding(0, 6, 0, 6);
            t.Controls.Add(l, 0, row);
            t.Controls.Add(input, 1, row);
            return l;
        }

        /// <summary>Fila que ocupa las dos columnas, para textos y avisos.</summary>
        public static void AddWide(TableLayoutPanel t, Control c)
        {
            int row = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(c, 0, row);
            t.SetColumnSpan(c, 2);
        }

        /// <summary>Texto de ayuda que pasa a la línea siguiente al llegar al ancho indicado.</summary>
        public static Label Paragraph(string text, Color color, int width)
        {
            return new Label { Text = text, AutoSize = true, MaximumSize = new Size(width, 0), ForeColor = color, Margin = new Padding(3, 8, 3, 8) };
        }

        public static Button PrimaryButton(string text)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                Padding = new Padding(10, 3, 10, 3),
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Current.Primary,
                ForeColor = Theme.Current.PrimaryText,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = b.FlatAppearance.MouseDownBackColor = Theme.Current.PrimaryHover;
            return b;
        }

        public static Button SecondaryButton(string text)
        {
            return new Button { Text = text, AutoSize = true, Padding = new Padding(10, 3, 10, 3) };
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

        /// <summary>Tarjeta con un título pequeño y una cifra grande.</summary>
        public static Control Card(string caption, Label value, Color accent)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Current.Card,
                Margin = new Padding(0, 8, 8, 8),
                Padding = new Padding(16, 10, 10, 6)
            };
            var strip = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accent };
            value.Dock = DockStyle.Fill;
            value.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            value.TextAlign = ContentAlignment.MiddleLeft;
            var cap = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = Theme.Current.MutedText
            };
            card.Controls.Add(value);
            card.Controls.Add(cap);
            card.Controls.Add(strip);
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
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                RowTemplate = { Height = 30 }
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.Current.Background;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Current.Background;
            g.ColumnHeadersDefaultCellStyle.ForeColor = g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.Current.Text;
            g.DefaultCellStyle.BackColor = Theme.Current.Card;
            g.DefaultCellStyle.ForeColor = g.DefaultCellStyle.SelectionForeColor = Theme.Current.Text;
            g.DefaultCellStyle.SelectionBackColor = Theme.Current.Selection;
            g.ColumnHeadersHeight = 32;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            return g;
        }

        public static void AddGridColumns(DataGridView g, params string[] headers)
        {
            foreach (string h in headers)
            {
                var col = new DataGridViewTextBoxColumn { HeaderText = h, SortMode = DataGridViewColumnSortMode.NotSortable };
                bool numeric = h == "Presupuesto" || h == "Gastado" || h == "Restante" || h == "Uso" || h == "Importe" || h == "A ahorros";
                if (numeric) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                if (h == "Descripción" || h == "Destino") col.FillWeight = 160;
                g.Columns.Add(col);
            }
        }

        /// <summary>Color del texto de una celda, que se mantiene al elegir la fila.</summary>
        public static void ColorText(DataGridViewCell cell, Color color)
        {
            cell.Style.ForeColor = cell.Style.SelectionForeColor = color;
        }

        public static void Warn(IWin32Window owner, string message)
        {
            MessageBox.Show(owner, message, "Revisa los datos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            MessageBox.Show(owner, ErrorMessages.For(ex), "Gestor Financiero", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Barra de progreso con color propio y una marca con el ritmo esperado del mes.</summary>
    internal sealed class ColorBar : Control
    {
        private double _ratio, _expected = -1;
        private Color _fill = Theme.Current.MutedText;

        public ColorBar()
        {
            DoubleBuffered = true;
            Height = 18;
        }

        public void Set(double ratio, double expected, Color fill)
        {
            _ratio = Math.Max(0, ratio);
            _expected = expected;
            _fill = fill;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Current.Line);
            int w = (int)Math.Round(Math.Min(_ratio, 1.0) * Width);
            using (var b = new SolidBrush(_fill)) e.Graphics.FillRectangle(b, 0, 0, w, Height);
            if (_expected > 0 && _expected < 1)
            {
                int x = (int)Math.Round(_expected * Width);
                using (var p = new Pen(Theme.Current.Text, 2)) e.Graphics.DrawLine(p, x, 0, x, Height);
            }
        }
    }
}
