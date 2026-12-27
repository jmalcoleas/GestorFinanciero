using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GestorFinancieroApp.Tests
{
    /// <summary>Piezas que Windows dibujaría siempre en claro: listas, fecha y calendario.</summary>
    [TestClass]
    public class ListasYFechasTests
    {
        [TestCleanup]
        public void VolverACiruela()
        {
            Theme.Current = Theme.Ciruela;
        }

        [TestMethod]
        [DataRow("27/12/2026", 2026, 12, 27)]
        [DataRow("  27/12/2026 ", 2026, 12, 27)]
        [DataRow(" 3/1/2026 ", 2026, 1, 3)] // primero el día
        [DataRow("03-01-2026", 2026, 1, 3)]
        [DataRow("3.1.26", 2026, 1, 3)]
        [DataRow("1/2/75", 2075, 2, 1)]
        [DataRow("27122026", 2026, 12, 27)]
        [DataRow("29/2/2028", 2028, 2, 29)]
        [DataRow("31/12/1999", 1999, 12, 31)] // se entiende; que esté fuera de los años admitidos se avisa aparte
        public void Fecha_SeEntiende(string texto, int año, int mes, int dia)
        {
            DateTime fecha;
            Assert.IsTrue(Dates.TryParse(texto, out fecha));
            Assert.AreEqual(new DateTime(año, mes, dia), fecha);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("hoy")]
        [DataRow("27/12")]
        [DataRow("12/27/2026")]
        [DataRow("31/4/2026")]
        [DataRow("29/2/2026")]
        [DataRow("2026-12-27")]
        [DataRow("1/1/202")]
        public void Fecha_SeRechazaLoQueNoEsUnaFecha(string texto)
        {
            DateTime fecha;
            Assert.IsFalse(Dates.TryParse(texto, out fecha));
        }

        [TestMethod]
        [DataRow(2026, 12, 2026, 11, 30)] // empieza en martes
        [DataRow(2026, 6, 2026, 6, 1)]    // en lunes
        [DataRow(2026, 11, 2026, 10, 26)] // en domingo
        public void LaHojaDelCalendario_EmpiezaEnLunes(int año, int mes, int añoLunes, int mesLunes, int diaLunes)
        {
            DateTime lunes = Dates.FirstShown(new DateTime(año, mes, 15));
            Assert.AreEqual(new DateTime(añoLunes, mesLunes, diaLunes), lunes);
            Assert.AreEqual(DayOfWeek.Monday, lunes.DayOfWeek);
        }

        [TestMethod]
        public void Calendario_SeManejaConElTeclado()
        {
            using (var calendario = new Calendar(new DateTime(2026, 1, 31)))
            {
                DateTime? elegido = null;
                bool cancelado = false;
                calendario.Picked += d => elegido = d;
                calendario.Cancelled += () => cancelado = true;

                Pulsar(calendario, Keys.PageDown);
                Assert.AreEqual(new DateTime(2026, 2, 28), calendario.Current);
                Pulsar(calendario, Keys.Right);
                Pulsar(calendario, Keys.Down);
                Assert.AreEqual(new DateTime(2026, 3, 8), calendario.Current);
                Assert.AreEqual("domingo, 8 de marzo de 2026", calendario.AccessibleName);
                Pulsar(calendario, Keys.End);
                Pulsar(calendario, Keys.Enter);
                Assert.AreEqual(new DateTime(2026, 3, 31), elegido);
                Assert.IsFalse(cancelado);
                Pulsar(calendario, Keys.Escape);
                Assert.IsTrue(cancelado);
            }
        }

        [TestMethod]
        public void Calendario_NoSaleDeLosAñosAdmitidos()
        {
            using (var calendario = new Calendar(Validation.MaxDate))
            {
                foreach (Keys tecla in new[] { Keys.Right, Keys.Down, Keys.PageDown }) Pulsar(calendario, tecla);
                Assert.AreEqual(Validation.MaxDate, calendario.Current);
            }
            using (var calendario = new Calendar(Validation.MinDate))
            {
                foreach (Keys tecla in new[] { Keys.Left, Keys.Up, Keys.PageUp }) Pulsar(calendario, tecla);
                Assert.AreEqual(Validation.MinDate, calendario.Current);
            }
        }

        [TestMethod]
        public void Calendario_SeEligeElDiaPulsado()
        {
            using (var calendario = new Calendar(new DateTime(2026, 12, 27)))
            {
                DateTime? elegido = null;
                calendario.Picked += d => elegido = d;
                var sitio = (Rectangle)typeof(Calendar).GetMethod("DayBounds", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(calendario, new object[] { 1 });
                Llamar(calendario, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, sitio.X + 5, sitio.Y + 5, 0));
                Assert.AreEqual(new DateTime(2026, 12, 1), elegido); // la hoja empieza el lunes 30 de noviembre
            }
        }

        [TestMethod]
        public void CampoDeFecha_ElCalendarioEmpiezaEnLoEscritoYEscribeLoElegido()
        {
            using (Form cuadro = Cuadro())
            {
                var fecha = new DateBox();
                FormGrid filas = Rellenar(cuadro, fecha);
                fecha.Text = "no es una fecha";
                using (Calendar calendario = fecha.NewCalendar()) Assert.AreEqual(DateTime.Today, calendario.Current);
                fecha.Text = "1/1/1990";
                using (Calendar calendario = fecha.NewCalendar()) Assert.AreEqual(Validation.MinDate, calendario.Current);

                fecha.Text = "4/5/26";
                filas.ShowError(fecha, "Escribe una fecha.");
                using (Calendar calendario = fecha.NewCalendar())
                {
                    Assert.AreEqual(new DateTime(2026, 5, 4), calendario.Current);
                    Pulsar(calendario, Keys.Right);
                    Pulsar(calendario, Keys.Enter);
                }
                Assert.AreEqual("05/05/2026", fecha.Text);
                Assert.AreEqual("", filas.ErrorOf(fecha));
            }
        }

        [TestMethod]
        public void CampoDeFecha_LasFlechasCambianDeDiaYAlSalirSeCompleta()
        {
            using (var fecha = new DateBox { Text = "31/12/26" })
            {
                Llamar(fecha, "OnLeave", EventArgs.Empty);
                Assert.AreEqual("31/12/2026", fecha.Text);
                Pulsar(fecha, Keys.Up);
                Assert.AreEqual("01/01/2027", fecha.Text);
                Pulsar(fecha, Keys.Down);
                Assert.AreEqual("31/12/2026", fecha.Text);

                fecha.Text = "mañana";
                Pulsar(fecha, Keys.Up);
                Llamar(fecha, "OnLeave", EventArgs.Empty);
                Assert.AreEqual("mañana", fecha.Text, "Lo que no se entiende no se toca.");
            }
        }

        [TestMethod]
        [DataRow("lista")]
        [DataRow("lista escrita")]
        [DataRow("fecha")]
        public void ErrorDeUnaListaOUnaFecha_TambienPintaElContorno(string cual)
        {
            using (Form cuadro = Cuadro())
            {
                Control campo = cual == "fecha" ? (Control)new DateBox() : new DropList(cual == "lista escrita");
                FormGrid filas = Rellenar(cuadro, campo);
                filas.ShowError(campo, "Revisa esto.");
                Assert.AreEqual(Theme.Current.Bad, Pixel(campo.Parent, 0, campo.Parent.Height / 2));
                filas.ClearError(campo);
                Assert.AreNotEqual(Theme.Current.Bad, Pixel(campo.Parent, 0, campo.Parent.Height / 2));
            }
        }

        [TestMethod]
        [DataRow(false, true)]
        [DataRow(true, true)]
        [DataRow(false, false)]
        [DataRow(true, false)]
        public void Lista_NoDejaNadaEnClaroEnElModoOscuro(bool escribir, bool activa)
        {
            Theme.Current = Theme.Noche;
            using (Form cuadro = Cuadro())
            {
                var lista = new DropList(escribir) { Enabled = activa };
                Rellenar(cuadro, lista);
                lista.Items.Add("Cenas");
                lista.Text = "Cenas";
                Color fondo = activa ? Theme.Noche.Card : Theme.Noche.Background;
                using (Bitmap imagen = Imagen(lista.Parent))
                {
                    // Lejos del texto y de la flecha todo es del color del campo, también donde Windows pinta sus bordes.
                    int x = imagen.Width / 2;
                    for (int y = 3; y < imagen.Height - 3; y++) Assert.AreEqual(fondo, Solido(imagen.GetPixel(x, y)), "Alto " + y);
                    // El texto se ve, también con la lista desactivada.
                    bool hayTexto = Enumerable.Range(6, 40).Any(i => Enumerable.Range(6, 22).Any(j => imagen.GetPixel(i, j).GetBrightness() > 0.8));
                    Assert.IsTrue(hayTexto);
                }
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Lista_AlAbrirseNoSeCreaDeNuevo(bool escribir)
        {
            using (Form cuadro = Cuadro())
            {
                var lista = new DropList(escribir);
                Rellenar(cuadro, lista);
                foreach (int cuantas in new[] { 0, 1, 20 })
                {
                    lista.Items.Clear();
                    for (int i = 0; i < cuantas; i++) lista.Items.Add("Categoría " + i);
                    IntPtr antes = lista.Handle;
                    Llamar(lista, "OnDropDown", EventArgs.Empty);
                    Assert.AreEqual(antes, lista.Handle, "Crearla otra vez a mitad de un clic cierra la app.");
                }
            }
        }

        [TestMethod]
        [DataRow(false, true)]
        [DataRow(true, true)]
        [DataRow(false, false)]
        [DataRow(true, false)]
        public void Lista_DesactivadaNoSeAbreAlPulsarla(bool escribir, bool activa)
        {
            using (Form cuadro = Cuadro())
            {
                var lista = new DropList(escribir) { Enabled = activa };
                Rellenar(cuadro, lista);
                lista.Items.Add("Gasto");
                Llamar(lista.Parent, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 60, 15, 0));
                Assert.AreEqual(activa, lista.DroppedDown);
                lista.DroppedDown = false;
            }
        }

        [TestMethod]
        public void CampoDeFecha_SePuedeCerrarElCuadroConElCalendarioAbierto()
        {
            var fecha = new DateBox { Text = "27/12/2026" };
            using (Form cuadro = Cuadro())
            {
                Rellenar(cuadro, fecha);
                fecha.OpenCalendar();
            }
            Assert.IsTrue(fecha.IsDisposed);
        }

        [TestMethod]
        public void Lista_SigueEmpezandoDondeLosDemasCampos()
        {
            using (Form cuadro = Cuadro())
            {
                var filas = new FormGrid(200);
                var lista = new DropList(true);
                var texto = new TextBox();
                filas.AddRow("Categoría", lista);
                filas.AddRow("Importe", texto);
                cuadro.Controls.Add(filas);
                cuadro.Show();
                Assert.AreEqual(texto.Parent.Bounds.Size, lista.Parent.Bounds.Size);
                Assert.AreEqual("Categoría", lista.AccessibilityObject.Name);
            }
        }

        private static Form Cuadro()
        {
            return new Form { BackColor = Theme.Current.Card, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, 0), ShowInTaskbar = false };
        }

        private static FormGrid Rellenar(Form cuadro, Control campo)
        {
            var filas = new FormGrid(200);
            filas.AddRow("Campo", campo);
            cuadro.Controls.Add(filas);
            cuadro.Show();
            return filas;
        }

        private static void Pulsar(Control pieza, Keys tecla)
        {
            Llamar(pieza, "OnKeyDown", new KeyEventArgs(tecla));
        }

        private static void Llamar(Control pieza, string metodo, EventArgs e)
        {
            pieza.GetType().GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(pieza, new object[] { e });
        }

        private static Bitmap Imagen(Control pieza)
        {
            var imagen = new Bitmap(pieza.Width, pieza.Height);
            pieza.DrawToBitmap(imagen, new Rectangle(Point.Empty, pieza.Size));
            return imagen;
        }

        private static Color Pixel(Control pieza, int x, int y)
        {
            using (Bitmap imagen = Imagen(pieza)) return Solido(imagen.GetPixel(x, y));
        }

        private static Color Solido(Color c)
        {
            return Color.FromArgb(c.R, c.G, c.B);
        }
    }
}
