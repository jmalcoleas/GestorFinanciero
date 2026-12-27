using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Campo de fecha: se escribe, se cambia de día con las flechas arriba y abajo, o se elige en el calendario con su
    /// botón, F4 o Alt+flecha abajo. El contorno y el botón los pone FieldFrame.
    /// </summary>
    internal sealed class DateBox : TextBox
    {
        private ToolStripDropDown _popup;
        private readonly Stopwatch _sinceClosed = new Stopwatch(); // parado hasta que se cierra uno

        public DateBox()
        {
            MaxLength = 20; // más de lo que ocupa una fecha, para no recortarla si se pega con espacios
        }

        public void SetDate(DateTime date)
        {
            Text = Dates.Format(date);
        }

        /// <summary>Lee la fecha escrita. Puede estar fuera de los años que admite la app.</summary>
        public bool TryRead(out DateTime date)
        {
            return Dates.TryParse(Text, out date);
        }

        /// <summary>Calendario que empieza en la fecha escrita, o en hoy si no se entiende, y que escribe en el campo la elegida.</summary>
        internal Calendar NewCalendar()
        {
            DateTime date;
            if (!TryRead(out date)) date = DateTime.Today;
            var calendar = new Calendar(Dates.Clamp(date));
            calendar.Picked += SetDate;
            return calendar;
        }

        internal bool CalendarJustClosed
        {
            get { return _sinceClosed.IsRunning && _sinceClosed.ElapsedMilliseconds < 200; }
        }

        public void OpenCalendar()
        {
            if (_popup != null && _popup.Visible) return;
            Focus();
            Calendar calendar = NewCalendar();
            var host = new ToolStripControlHost(calendar) { AutoSize = false, Size = calendar.Size, Margin = Padding.Empty, Padding = Padding.Empty };
            var popup = new ToolStripDropDown { Padding = Padding.Empty, DropShadowEnabled = false, BackColor = Theme.Current.Card };
            popup.Items.Add(host);
            calendar.Picked += picked => popup.Close();
            calendar.Cancelled += () => popup.Close();
            popup.Opened += (s, e) => calendar.Focus();
            popup.Closed += (s, e) =>
            {
                _sinceClosed.Restart();
                if (IsDisposed || !IsHandleCreated) return; // se está cerrando el cuadro: lo libera Dispose
                _popup = null;
                // Se libera después: ahora Windows aún lo está usando.
                BeginInvoke((Action)popup.Dispose);
                if (e.CloseReason != ToolStripDropDownCloseReason.AppClicked) Focus();
            };
            _popup = popup;
            Control frame = Parent ?? this;
            popup.Show(frame, new Point(0, frame.Height + 2));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            DateTime date;
            if (e.KeyData == Keys.F4 || e.KeyData == (Keys.Alt | Keys.Down)) OpenCalendar();
            else if ((e.KeyData == Keys.Up || e.KeyData == Keys.Down) && TryRead(out date) && Validation.IsDate(date))
            {
                SetDate(Dates.Clamp(date.AddDays(e.KeyData == Keys.Up ? 1 : -1)));
                SelectAll();
            }
            else return;
            e.Handled = e.SuppressKeyPress = true;
        }

        /// <summary>Al salir se completa lo escrito a medias, como "3/1/26", para que se vea qué fecha se ha entendido.</summary>
        protected override void OnLeave(EventArgs e)
        {
            DateTime date;
            if (TryRead(out date) && Validation.IsDate(date) && Text != Dates.Format(date)) SetDate(date);
            base.OnLeave(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _popup != null) _popup.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Hoja de un mes para elegir un día. Con el teclado: flechas, Re Pág y Av Pág para cambiar de mes, Inicio y Fin
    /// para el primer y el último día, Intro para elegir y Escape para salir.
    /// </summary>
    internal sealed class Calendar : Control
    {
        private const int Side = 12;
        private const int Rows = 6;
        private const string DayLetters = "LMXJVSD";
        private const TextFormatFlags Centered = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                                 TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        private readonly Size _cell;
        private readonly Rectangle _previous, _next, _title, _today;
        private readonly DateTime _chosen;
        private DateTime _current; // el día en el que está el teclado; su mes es el que se ve
        private Point _mouse = new Point(-1, -1);

        public event Action<DateTime> Picked;
        public event Action Cancelled;

        public Calendar(DateTime date)
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            Font = Ui.Base;
            _chosen = _current = date.Date;
            // Las medidas salen de la letra, para que crezcan con ella.
            _cell = new Size(Font.Height * 2, Font.Height + 12);
            int width = 7 * _cell.Width + 2 * Side;
            _previous = new Rectangle(Side, Side, _cell.Width, _cell.Height);
            _next = new Rectangle(width - Side - _cell.Width, Side, _cell.Width, _cell.Height);
            _title = Rectangle.FromLTRB(_previous.Right, Side, _next.Left, _previous.Bottom);
            _today = new Rectangle(Side, Side + (Rows + 2) * _cell.Height + 4, 7 * _cell.Width, _cell.Height);
            Size = new Size(width, _today.Bottom + Side - 4);
            AccessibleRole = AccessibleRole.Table;
            Announce();
        }

        internal DateTime Current { get { return _current; } }

        /// <summary>Sitio de un día en la hoja, contando desde 0.</summary>
        private Rectangle DayBounds(int index)
        {
            return new Rectangle(Side + index % 7 * _cell.Width, Side + (index / 7 + 2) * _cell.Height, _cell.Width, _cell.Height);
        }

        private void MoveTo(DateTime date)
        {
            _current = Dates.Clamp(date);
            Announce();
            Invalidate();
        }

        // La hoja es un dibujo: el lector de pantalla solo puede leer el nombre, así que dice el día en el que se está.
        private void Announce()
        {
            AccessibleName = Dates.LongFormat(_current);
            if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
        }

        private void Pick(DateTime date)
        {
            if (Validation.IsDate(date) && Picked != null) Picked(date);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down: case Keys.Enter: case Keys.Escape:
                case Keys.Home: case Keys.End: case Keys.PageUp: case Keys.PageDown:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            var first = new DateTime(_current.Year, _current.Month, 1);
            switch (e.KeyData)
            {
                case Keys.Left: MoveTo(_current.AddDays(-1)); break;
                case Keys.Right: MoveTo(_current.AddDays(1)); break;
                case Keys.Up: MoveTo(_current.AddDays(-7)); break;
                case Keys.Down: MoveTo(_current.AddDays(7)); break;
                case Keys.PageUp: MoveTo(_current.AddMonths(-1)); break;
                case Keys.PageDown: MoveTo(_current.AddMonths(1)); break;
                case Keys.Home: MoveTo(first); break;
                case Keys.End: MoveTo(first.AddMonths(1).AddDays(-1)); break;
                case Keys.Enter: case Keys.Space: Pick(_current); break;
                case Keys.Escape: case Keys.F4: if (Cancelled != null) Cancelled(); break;
                default: return;
            }
            e.Handled = e.SuppressKeyPress = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _mouse = e.Location;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _mouse = new Point(-1, -1);
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (e.Delta != 0) MoveTo(_current.AddMonths(e.Delta > 0 ? -1 : 1));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            if (_previous.Contains(e.Location)) MoveTo(_current.AddMonths(-1));
            else if (_next.Contains(e.Location)) MoveTo(_current.AddMonths(1));
            else if (_today.Contains(e.Location)) Pick(DateTime.Today);
            else
                for (int i = 0; i < Rows * 7; i++)
                    if (DayBounds(i).Contains(e.Location))
                    {
                        Pick(Dates.FirstShown(_current).AddDays(i));
                        return;
                    }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = Theme.Current;
            Graphics g = e.Graphics;
            g.Clear(t.Card);
            using (var pen = new Pen(t.Border)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

            foreach (Rectangle zone in new[] { _previous, _next, _today })
                if (zone.Contains(_mouse)) Shapes.Fill(g, zone, 6, t.Selection);
            Shapes.Icon(g, "\uE76B", _previous, t.Text);
            Shapes.Icon(g, "\uE76C", _next, t.Text);
            TextRenderer.DrawText(g, Money.MonthName(_current), Ui.Strong, _title, t.Text, Centered);
            TextRenderer.DrawText(g, "Hoy", Font, _today, t.Primary, Centered);
            for (int i = 0; i < 7; i++)
            {
                Rectangle r = DayBounds(i);
                r.Y -= _cell.Height;
                TextRenderer.DrawText(g, DayLetters[i].ToString(), Ui.Small, r, t.MutedText, Centered);
            }

            DateTime first = Dates.FirstShown(_current);
            for (int i = 0; i < Rows * 7; i++)
            {
                DateTime day = first.AddDays(i);
                if (!Validation.IsDate(day)) continue;
                Rectangle r = DayBounds(i);
                Rectangle body = Rectangle.Inflate(r, -2, -1);
                bool chosen = day == _chosen;
                if (chosen) Shapes.Fill(g, body, 6, t.Primary);
                else if (r.Contains(_mouse)) Shapes.Fill(g, body, 6, t.Selection);
                // Un contorno separado para el teclado, que se ve también sobre el día elegido.
                if (day == _current) Shapes.Outline(g, chosen ? Rectangle.Inflate(body, -2, -2) : body, 5, chosen ? t.PrimaryText : t.Primary, chosen ? 1 : 2);
                TextRenderer.DrawText(g, day.Day.ToString(), day == DateTime.Today ? Ui.Strong : Font, r,
                    chosen ? t.PrimaryText : day.Month != _current.Month ? t.MutedText : day == DateTime.Today ? t.Primary : t.Text, Centered);
            }
        }
    }
}
