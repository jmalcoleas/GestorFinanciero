using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace GestorFinancieroApp.UI
{
    /// <summary>Dibujo de las formas redondeadas de la guía de estilo.</summary>
    internal static class Shapes
    {
        public static void Fill(Graphics g, RectangleF r, float radius, Color color)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            GraphicsState before = Smooth(g);
            using (GraphicsPath path = Rounded(r, radius))
            using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
            g.Restore(before);
        }

        /// <summary>Contorno por dentro del rectángulo, para que no se corte en los bordes de la pieza.</summary>
        public static void Outline(Graphics g, Rectangle r, float radius, Color color, float width)
        {
            var inner = new RectangleF(r.X + width / 2, r.Y + width / 2, r.Width - width, r.Height - width);
            if (inner.Width <= 0 || inner.Height <= 0) return;
            GraphicsState before = Smooth(g);
            using (GraphicsPath path = Rounded(inner, radius))
            using (var pen = new Pen(color, width)) g.DrawPath(pen, path);
            g.Restore(before);
        }

        // Half hace que los bordes rectos coincidan con los píxeles: sin él, el trazo cae entre dos y sale a medio color.
        private static GraphicsState Smooth(Graphics g)
        {
            GraphicsState before = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            return before;
        }

        /// <summary>Icono centrado, escrito con la letra de iconos de Windows.</summary>
        public static void Icon(Graphics g, string icon, Rectangle r, Color color, Font font = null)
        {
            GraphicsState before = g.Save();
            g.TextRenderingHint = TextRenderingHint.AntiAlias; // el suavizado normal del texto deja bordes de colores en trazos tan finos
            using (var format = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var brush = new SolidBrush(color)) g.DrawString(icon, font ?? Ui.Icons, brush, r, format);
            g.Restore(before);
        }

        /// <summary>Color que hay detrás de una pieza, para pintar lo que queda fuera de sus esquinas.</summary>
        public static Color Behind(Control c)
        {
            return c.Parent == null ? Theme.Current.Card : c.Parent.BackColor;
        }

        private static GraphicsPath Rounded(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal enum ButtonKind { Primary, Secondary, Text, Danger }

    /// <summary>Botón de la app. Cambia con el ratón encima, al llegar con el teclado y al desactivarse.</summary>
    internal sealed class AppButton : Button
    {
        /// <summary>Aire que deja un botón de texto a cada lado de sus letras.</summary>
        internal const int TextInset = 8;

        private const int ButtonHeight = 34;
        private const int Radius = 6;

        private readonly ButtonKind _kind;
        private bool _hover;

        internal ButtonKind Kind { get { return _kind; } }

        public AppButton(ButtonKind kind, string text)
        {
            _kind = kind;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Text = text;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width;
            return new Size(text + (_kind == ButtonKind.Text ? 2 * TextInset : 28), ButtonHeight);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = Theme.Current;
            Graphics g = e.Graphics;
            Color behind = Shapes.Behind(this);
            bool focused = Focused && ShowFocusCues;
            Rectangle all = ClientRectangle;
            g.Clear(behind);

            Color text;
            if (_kind == ButtonKind.Primary)
            {
                // Con el teclado se separa el contorno del botón, porque los dos son del mismo color.
                Rectangle body = focused ? Rectangle.Inflate(all, -3, -3) : all;
                Shapes.Fill(g, body, Radius, !Enabled ? t.Selection : _hover ? t.PrimaryHover : t.Primary);
                text = Enabled ? t.PrimaryText : t.MutedText;
            }
            else
            {
                if (_hover && Enabled) Shapes.Fill(g, all, Radius, t.Selection);
                if (_kind != ButtonKind.Text && !focused) Shapes.Outline(g, all, Radius, Enabled ? t.Border : t.Line, 1);
                text = !Enabled ? t.MutedText : _kind == ButtonKind.Text ? t.Primary : _kind == ButtonKind.Danger ? t.Bad : t.Text;
            }
            if (focused) Shapes.Outline(g, all, Radius, t.Primary, 2);

            TextRenderer.DrawText(g, Text, Font, all, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Opción de la barra lateral, con su icono. La de la página abierta lleva una raya Destacado y va en seminegrita.</summary>
    internal sealed class SidebarButton : Button
    {
        private const int StripeWidth = 4;
        private const int IconLeft = 16, IconWidth = 34, TextLeft = 62; // en línea con la inicial y el saludo de arriba

        private readonly string _icon;
        private bool _hover, _active;

        public SidebarButton(string text, string icon)
        {
            _icon = icon;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            Text = text;
            Height = 44;
            Cursor = Cursors.Hand;
        }

        public bool Active
        {
            get { return _active; }
            set
            {
                _active = value;
                AccessibleDescription = value ? "Página abierta" : null; // para el lector de pantalla, que no ve la raya ni la seminegrita
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = Theme.Current;
            e.Graphics.Clear(_active || _hover ? t.SidebarHover : t.Sidebar);
            // La raya y la seminegrita distinguen la página abierta de la opción que solo tiene el ratón encima.
            if (_active)
                using (var brush = new SolidBrush(t.Highlight)) e.Graphics.FillRectangle(brush, 0, 0, StripeWidth, Height);
            if (Focused && ShowFocusCues) Shapes.Outline(e.Graphics, Rectangle.Inflate(ClientRectangle, -StripeWidth - 3, -3), 6, t.SidebarText, 2);
            Shapes.Icon(e.Graphics, _icon, new Rectangle(IconLeft, 0, IconWidth, Height), t.SidebarText, Ui.SidebarIcons);
            TextRenderer.DrawText(e.Graphics, Text, _active ? Ui.Strong : Ui.Base, new Rectangle(TextLeft, 0, Width - TextLeft, Height), t.SidebarText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>
    /// Selector de apartados de una página: la opción activa va en seminegrita y subrayada. Es un grupo de opciones,
    /// así que con el teclado se cambia con las flechas.
    /// </summary>
    internal sealed class Selector : FlowLayoutPanel
    {
        public const int BarHeight = 36;

        public Selector(params SelectorOption[] options)
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            WrapContents = false;
            Dock = DockStyle.Fill;
            Margin = Padding.Empty;
            Controls.AddRange(options);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.Current.Line)) e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }
    }

    internal sealed class SelectorOption : RadioButton
    {
        private bool _hover;

        public SelectorOption(string text)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            Text = text;
            Font = Ui.Base;
            Margin = new Padding(0, 0, 24, 0);
            Cursor = Cursors.Hand;
            // El ancho es el de la seminegrita, para que nada se mueva al cambiar de apartado.
            Size = new Size(TextRenderer.MeasureText(text, Ui.Strong, Size.Empty, TextFormatFlags.NoPadding).Width + 4, Selector.BarHeight);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = Theme.Current;
            Graphics g = e.Graphics;
            g.Clear(Shapes.Behind(this));
            using (var line = new SolidBrush(t.Line)) g.FillRectangle(line, 0, Height - 1, Width, 1);
            if (Checked)
                using (var mark = new SolidBrush(t.Primary)) g.FillRectangle(mark, 0, Height - 2, Width, 2);
            if (Focused && ShowFocusCues) Shapes.Outline(g, new Rectangle(0, 3, Width, Height - 9), 6, t.Primary, 2);
            TextRenderer.DrawText(g, Text, Checked ? Ui.Strong : Ui.Base, new Rectangle(0, 0, Width, Height - 3),
                Checked || _hover ? t.Text : t.MutedText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>Frase y botón que salen en lugar de una lista vacía.</summary>
    internal sealed class EmptyState : TableLayoutPanel
    {
        public readonly Button Button;

        public EmptyState(string text, Button button)
        {
            Button = button;
            Dock = DockStyle.Fill;
            Visible = false;
            ColumnCount = 1;
            RowCount = 4;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            var phrase = new Label
            {
                Text = text,
                AutoSize = true,
                MaximumSize = new Size(440, 0),
                Anchor = AnchorStyles.None,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Theme.Current.MutedText,
                Margin = new Padding(0, 0, 0, 12)
            };
            button.Anchor = AnchorStyles.None;
            Controls.Add(phrase, 0, 1);
            Controls.Add(button, 0, 2);
        }
    }

    /// <summary>Círculo con la inicial del nombre.</summary>
    internal sealed class Avatar : Control
    {
        private readonly string _initial;

        public Avatar(string name)
        {
            _initial = InitialOf(name);
            DoubleBuffered = true;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = "Tu inicial";
        }

        /// <summary>Primera letra en mayúscula. Un emoji o una letra con tilde aparte cuentan como una sola.</summary>
        internal static string InitialOf(string name)
        {
            name = (name ?? "").Trim();
            // Caracteres invisibles que a veces se cuelan al copiar y pegar: dejarían el círculo vacío.
            while (name.Length > 0 && char.GetUnicodeCategory(name[0]) == UnicodeCategory.Format) name = name.Substring(1).TrimStart();
            return name.Length == 0 ? "?" : StringInfo.GetNextTextElement(name).ToUpper(CultureInfo.CurrentCulture);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Shapes.Behind(this));
            Shapes.Fill(e.Graphics, ClientRectangle, Width / 2f, Theme.Current.Highlight);
            TextRenderer.DrawText(e.Graphics, _initial, Width > 40 ? Ui.Title : Ui.Base, ClientRectangle, Theme.Current.HighlightText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>Botón pequeño de un campo, solo con un icono. Con el teclado no se para en él: el campo tiene su propia tecla.</summary>
    internal sealed class FieldButton : Button
    {
        private readonly string _icon;
        private bool _hover;

        public FieldButton(string icon, string name)
        {
            _icon = icon;
            AccessibleName = name;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            if (_hover) Shapes.Fill(e.Graphics, ClientRectangle, 4, Theme.Current.Selection);
            Shapes.Icon(e.Graphics, _icon, ClientRectangle, _hover ? Theme.Current.Text : Theme.Current.MutedText);
        }
    }

    /// <summary>
    /// Contorno redondeado de un campo de texto, una lista o una fecha. Al estar en él pasa a Principal y se hace más grueso.
    /// </summary>
    internal sealed class FieldFrame : Panel
    {
        private const int Radius = 6;
        private const int SidePadding = 10;
        private const int ButtonWidth = 28;

        private readonly Control _field;
        private readonly FieldButton _button; // solo en las fechas
        private bool _hasError;

        public FieldFrame(Control field, int height = 34)
        {
            _field = field;
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = height;

            var box = field as TextBox;
            if (box != null)
            {
                box.BorderStyle = BorderStyle.None;
                Cursor = Cursors.IBeam;
            }
            field.ForeColor = Theme.Current.Text;
            field.BackColor = Fill;
            field.GotFocus += (s, e) => Invalidate();
            field.LostFocus += (s, e) => Invalidate();
            field.EnabledChanged += (s, e) =>
            {
                field.BackColor = Fill;
                Invalidate();
            };
            Controls.Add(field);

            var date = field as DateBox;
            if (date == null) return;
            _button = new FieldButton("\uE787", "Abrir el calendario") { BackColor = Fill };
            // Al pulsar el botón con el calendario abierto, Windows lo cierra antes: soltarlo no debe volver a abrirlo.
            bool closing = false;
            _button.MouseDown += (s, e) => closing = date.CalendarJustClosed;
            _button.Click += (s, e) =>
            {
                if (!closing) date.OpenCalendar();
                closing = false;
            };
            Controls.Add(_button);
        }

        /// <summary>Pinta el contorno en color Mal.</summary>
        public bool HasError
        {
            get { return _hasError; }
            set
            {
                _hasError = value;
                Invalidate();
            }
        }

        // Un campo que no se puede cambiar toma el color del fondo de la ventana.
        private Color Fill
        {
            get
            {
                var box = _field as TextBox;
                return !_field.Enabled || box != null && box.ReadOnly ? Theme.Current.Background : Theme.Current.Card;
            }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            var box = _field as TextBox;
            if (box == null)
            {
                // La lista llega casi al borde, para que al abrirse mida lo mismo que el campo. Su texto ya deja el margen.
                _field.SetBounds(2, (Height - _field.Height) / 2, Math.Max(0, Width - 4), _field.Height);
                return;
            }
            int height = box.PreferredHeight;
            int right = _button == null ? SidePadding : ButtonWidth + 4;
            box.SetBounds(SidePadding, (Height - height) / 2, Math.Max(0, Width - SidePadding - right), height);
            if (_button != null) _button.SetBounds(Width - ButtonWidth - 3, 3, ButtonWidth, Height - 6);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!_field.Enabled) return; // Windows entrega aquí los clics sobre un campo desactivado
            _field.Focus();
            var list = _field as DropList;
            if (list != null) list.DroppedDown = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Shapes.Behind(this));
            Shapes.Fill(e.Graphics, ClientRectangle, Radius, Fill);
            Shapes.Outline(e.Graphics, ClientRectangle, Radius,
                _hasError ? Theme.Current.Bad : _field.Focused ? Theme.Current.Primary : Theme.Current.Border, _field.Focused ? 2 : 1);
        }
    }

    /// <summary>
    /// Frase que acaba en un importe. Si no cabe a lo ancho, el importe pasa entero a la línea siguiente: Windows lo
    /// partiría por el signo menos o por el símbolo del euro.
    /// </summary>
    internal sealed class AmountLabel : Label
    {
        private const int TextLeft = 4, LineGap = 3; // en línea con los demás textos de la tarjeta

        /// <summary>El texto en una línea o, si no cabe en ese ancho, en dos.</summary>
        internal string Fit(int width)
        {
            int euro = Text.LastIndexOf('€');
            int cut = euro < 2 ? -1 : Text.LastIndexOf(' ', euro - 2); // el espacio de antes del importe, no el que lleva el €
            return cut < 0 || Measure(Text).Width <= width ? Text : Text.Substring(0, cut) + "\n" + Text.Substring(cut + 1);
        }

        private Size Measure(string text)
        {
            return TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix) + new Size(TextLeft, LineGap);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            // Windows pregunta con 0 o 1 cuando no hay límite de ancho.
            return Measure(Fit(proposedSize.Width <= 1 ? int.MaxValue : proposedSize.Width));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TextRenderer.DrawText(e.Graphics, Fit(Width), Font, new Point(TextLeft, 0), ForeColor,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Fondo de tarjeta con las esquinas redondeadas.</summary>
    internal sealed class CardPanel : Panel
    {
        private const int Radius = 10;

        public CardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Current.Card;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Shapes.Behind(this));
            Shapes.Fill(e.Graphics, ClientRectangle, Radius, BackColor);
        }
    }

    /// <summary>Barra de progreso con color propio y, si se indica, una marca con el ritmo esperado del mes.</summary>
    internal sealed class ColorBar : Control
    {
        private const int BarHeight = 8;

        private double _ratio, _expected = -1;
        private Color _fill = Theme.Current.MutedText;
        private readonly Color _track;

        public ColorBar() : this(Theme.Current.Line) { }

        /// <param name="track">Color del hueco, la parte sin llenar.</param>
        public ColorBar(Color track)
        {
            _track = track;
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.Selectable, false); // no se usa con el teclado
            TabStop = false;
            Height = 18;
        }

        /// <summary>Dibuja la barra centrada en el espacio indicado. También la usan las tablas.</summary>
        public static void Draw(Graphics g, Rectangle r, double ratio, Color fill, Color track)
        {
            int y = r.Y + (r.Height - BarHeight) / 2;
            Shapes.Fill(g, new RectangleF(r.X, y, r.Width, BarHeight), BarHeight / 2f, track);
            float done = (float)(Math.Min(ratio, 1.0) * r.Width);
            // Con muy poco gastado, un punto del ancho de la barra: menos no se vería redondeado.
            if (ratio > 0) Shapes.Fill(g, new RectangleF(r.X, y, Math.Max(done, BarHeight), BarHeight), BarHeight / 2f, fill);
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
            Graphics g = e.Graphics;
            g.Clear(Shapes.Behind(this));
            Draw(g, ClientRectangle, _ratio, _fill, _track);
            if (_expected > 0 && _expected < 1)
            {
                // Sobresale de la barra para que se vea igual sobre la parte llena y la vacía.
                int x = Math.Max(1, Math.Min(Width - 1, (int)Math.Round(_expected * Width)));
                using (var p = new Pen(Theme.Current.Text, 2)) g.DrawLine(p, x, 0, x, Height);
            }
        }
    }
}
