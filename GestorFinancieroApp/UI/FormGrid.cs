using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Campos de un cuadro: la etiqueta a la izquierda, el campo a la derecha y, debajo, su error si lo hay.
    /// El error se quita solo al cambiar el campo.
    /// </summary>
    internal sealed class FormGrid : TableLayoutPanel
    {
        private sealed class Field
        {
            public Label Label;
            public Label Error;
            public FieldFrame Frame; // solo en los campos de texto
            public Control Outer;    // lo que está en la tabla: el contorno o el propio campo
        }

        private readonly Dictionary<Control, Field> _fields = new Dictionary<Control, Field>();
        private readonly int _inputWidth;

        public FormGrid(int inputWidth)
        {
            _inputWidth = inputWidth;
            Dock = DockStyle.Fill;
            AutoSize = true;
            ColumnCount = 2;
            RowCount = 0;
            Padding = new Padding(16, 16, 16, 8);
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, inputWidth));
        }

        public void AddRow(string label, Control input)
        {
            input.AccessibleName = label; // para los lectores de pantalla
            var box = input as TextBox;
            var field = new Field
            {
                Label = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 14, 8) },
                Error = new Label
                {
                    AutoSize = true,
                    MaximumSize = new Size(_inputWidth, 0),
                    Font = Ui.Small,
                    ForeColor = Theme.Current.Bad,
                    Margin = new Padding(0, 0, 0, 4),
                    Visible = false
                },
                Frame = box == null ? null : new FieldFrame(box)
            };
            field.Outer = field.Frame ?? input;
            field.Outer.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            field.Outer.Margin = new Padding(0, 6, 0, 6);
            _fields.Add(input, field);
            input.TextChanged += (s, e) => ClearError(input);
            var date = input as DateTimePicker;
            if (date != null) date.ValueChanged += (s, e) => ClearError(input);

            int row = NewRow();
            Controls.Add(field.Label, 0, row);
            Controls.Add(field.Outer, 1, row);
            Controls.Add(field.Error, 1, NewRow());
        }

        /// <summary>Fila que ocupa las dos columnas, para textos y avisos.</summary>
        public void AddWide(Control c)
        {
            AlignLeft(c);
            Controls.Add(c, 0, NewRow());
            SetColumnSpan(c, 2);
        }

        /// <summary>Ayuda debajo del último campo.</summary>
        public void AddHint(Control c)
        {
            AlignLeft(c);
            Controls.Add(c, 1, NewRow());
        }

        // Sin margen a la izquierda, para que los textos empiecen donde las etiquetas y los campos.
        private static void AlignLeft(Control c)
        {
            c.Margin = new Padding(0, c.Margin.Top, c.Margin.Right, c.Margin.Bottom);
        }

        /// <summary>Muestra u oculta un campo con su etiqueta.</summary>
        public void ShowRow(Control input, bool visible)
        {
            Field field = _fields[input];
            ClearError(input);
            field.Label.Visible = field.Outer.Visible = visible;
        }

        /// <summary>Explica debajo del campo qué hay que corregir y lleva a él.</summary>
        public void ShowError(Control input, string message)
        {
            Field field = _fields[input];
            field.Error.Visible = true;
            field.Error.Text = message;
            if (field.Frame != null) field.Frame.HasError = true;
            input.AccessibleDescription = message;
            input.Focus();
        }

        public void ClearError(Control input)
        {
            Field field = _fields[input];
            field.Error.Visible = false;
            field.Error.Text = "";
            if (field.Frame != null) field.Frame.HasError = false;
            input.AccessibleDescription = null;
        }

        /// <summary>El error de un campo, o "" si no tiene.</summary>
        internal string ErrorOf(Control input)
        {
            return _fields[input].Error.Text;
        }

        private int NewRow()
        {
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return RowCount++;
        }
    }
}
