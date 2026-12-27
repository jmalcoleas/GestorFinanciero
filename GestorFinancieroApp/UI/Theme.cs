using System.Drawing;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Colores de la aplicación, con los nombres de la guía de estilo (docs\3-UI-UX.md). Las pantallas los piden
    /// siempre a Theme.Current y nunca escriben un código de color, para que cambiar de tema lo cambie todo.
    /// </summary>
    internal sealed class Theme
    {
        /// <summary>Tema claro, el de inicio.</summary>
        public static readonly Theme Ciruela = new Theme
        {
            Sidebar = Hex(0x43213F),
            SidebarText = Hex(0xEBDCE8),
            SidebarHover = Hex(0x5A3155),
            Highlight = Hex(0xF2A65A),
            HighlightText = Hex(0x3A1B36),
            Background = Hex(0xF4F1F5),
            Card = Hex(0xFFFFFF),
            Text = Hex(0x2B1A29),
            MutedText = Hex(0x6E5F6C),
            Primary = Hex(0x7D2E68),
            PrimaryHover = Hex(0x672455),
            PrimaryText = Hex(0xFFFFFF),
            Good = Hex(0x256F4D),
            Warning = Hex(0x995A00),
            Bad = Hex(0xB8323F),
            Savings = Hex(0x4C5FA8),
            TagText = Hex(0xFFFFFF),
            Line = Hex(0xE3DAE2),
            Border = Hex(0x8E7C8B),
            Selection = Hex(0xF3E6EF)
        };

        /// <summary>Modo oscuro.</summary>
        public static readonly Theme Noche = new Theme
        {
            Sidebar = Hex(0x100F24),
            SidebarText = Hex(0xC3C0E0),
            SidebarHover = Hex(0x24224A),
            Highlight = Hex(0x7C6CF2),
            HighlightText = Hex(0x0D0C1D),
            Background = Hex(0x191833),
            Card = Hex(0x262449),
            Text = Hex(0xF1F0FA),
            MutedText = Hex(0xA9A6CC),
            Primary = Hex(0xFFC857),
            PrimaryHover = Hex(0xFFD67F),
            PrimaryText = Hex(0x1B1A33),
            Good = Hex(0x6FD39B),
            Warning = Hex(0xFFB454),
            Bad = Hex(0xFF8A8A),
            Savings = Hex(0x6EC6F5),
            TagText = Hex(0x191833),
            Line = Hex(0x3C3968),
            Border = Hex(0x7E7AB0),
            Selection = Hex(0x35326A),
            IsDark = true
        };

        private static Theme _current = Ciruela;

        private Theme() { }

        /// <summary>Tema en uso. De momento solo lo cambian las pruebas: el modo oscuro aún no se puede activar.</summary>
        public static Theme Current
        {
            get { return _current; }
            internal set { _current = value; }
        }

        /// <summary>Para lo que dibuja Windows, que solo distingue entre claro y oscuro.</summary>
        public bool IsDark { get; private set; }

        /// <summary>Barra lateral y tarjeta destacada.</summary>
        public Color Sidebar { get; private set; }
        public Color SidebarText { get; private set; }

        /// <summary>Opción con el ratón encima y página abierta.</summary>
        public Color SidebarHover { get; private set; }

        /// <summary>Raya de la página abierta, inicial del perfil y cifra principal.</summary>
        public Color Highlight { get; private set; }
        public Color HighlightText { get; private set; }

        /// <summary>Fondo de la ventana.</summary>
        public Color Background { get; private set; }

        /// <summary>Tarjetas, tablas y cuadros.</summary>
        public Color Card { get; private set; }
        public Color Text { get; private set; }

        /// <summary>Etiquetas y ayudas.</summary>
        public Color MutedText { get; private set; }

        /// <summary>Botón principal y enlaces.</summary>
        public Color Primary { get; private set; }
        public Color PrimaryHover { get; private set; }
        public Color PrimaryText { get; private set; }

        /// <summary>Ingresos y buen estado.</summary>
        public Color Good { get; private set; }

        /// <summary>Casi agotado.</summary>
        public Color Warning { get; private set; }

        /// <summary>Gastos y excedido.</summary>
        public Color Bad { get; private set; }
        public Color Savings { get; private set; }

        /// <summary>Texto sobre Good, Warning y Bad.</summary>
        public Color TagText { get; private set; }

        /// <summary>Separadores y barras vacías.</summary>
        public Color Line { get; private set; }

        /// <summary>Contorno de los campos y botones secundarios.</summary>
        public Color Border { get; private set; }

        /// <summary>Fila elegida.</summary>
        public Color Selection { get; private set; }

        public Color OfLevel(Level level)
        {
            switch (level)
            {
                case Level.Good: return Good;
                case Level.Warning: return Warning;
                case Level.Over: return Bad;
                default: return MutedText;
            }
        }

        private static Color Hex(int rgb)
        {
            return Color.FromArgb(rgb >> 16, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }
    }
}
