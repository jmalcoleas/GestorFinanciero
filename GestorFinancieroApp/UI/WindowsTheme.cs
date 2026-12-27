using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Pide a Windows que dibuje en oscuro lo que no dibuja la app: la barra de título y las de desplazamiento.
    /// Si una versión de Windows no lo admite, no pasa nada: se quedan claras.
    /// </summary>
    internal static class WindowsTheme
    {
        private const int DarkTitleOld = 19; // Windows 10 anterior a la versión 2004
        private const int DarkTitle = 20;
        private const int TitleColor = 35;   // desde Windows 11
        private const int DefaultColor = -1;

        /// <summary>La barra de título de la ventana sigue el tema.</summary>
        public static void FollowTitleBar(Form form)
        {
            form.HandleCreated += (s, e) => ApplyTitleBar(form);
            if (form.IsHandleCreated) ApplyTitleBar(form);
        }

        /// <summary>Las barras de desplazamiento de un panel o de una tabla siguen el tema.</summary>
        public static void FollowScrollBars(Control control)
        {
            // Las de una tabla son piezas aparte, dentro de ella.
            Control[] targets = control is DataGridView ? control.Controls.OfType<ScrollBar>().ToArray<Control>() : new[] { control };
            foreach (Control target in targets)
            {
                Control bar = target;
                bar.HandleCreated += (s, e) => ApplyScrollBars(bar.Handle);
                if (bar.IsHandleCreated) ApplyScrollBars(bar.Handle);
            }
        }

        public static void ApplyScrollBars(IntPtr handle)
        {
            if (Theme.Current.IsDark) SetWindowTheme(handle, "DarkMode_Explorer", null);
        }

        private static void ApplyTitleBar(Form form)
        {
            int dark = Theme.Current.IsDark ? 1 : 0;
            if (DwmSetWindowAttribute(form.Handle, DarkTitle, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(form.Handle, DarkTitleOld, ref dark, sizeof(int));
            // El oscuro de Windows es gris. Con el fondo de la ventana no se nota el corte.
            int color = Theme.Current.IsDark ? ColorTranslator.ToWin32(form.BackColor) : DefaultColor;
            DwmSetWindowAttribute(form.Handle, TitleColor, ref color, sizeof(int));
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr window, string app, string idList);
    }
}
