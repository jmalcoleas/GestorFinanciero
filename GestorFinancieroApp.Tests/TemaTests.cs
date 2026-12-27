using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GestorFinancieroApp.Tests
{
    [TestClass]
    public class TemaTests
    {
        private static readonly Dictionary<string, Theme> Temas = new Dictionary<string, Theme>
        {
            { "Ciruela", Theme.Ciruela },
            { "Noche", Theme.Noche }
        };

        [TestMethod]
        public void LosDosTemasTienenTodosLosColores()
        {
            PropertyInfo[] piezas = typeof(Theme).GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.PropertyType == typeof(Color)).ToArray();
            Assert.AreEqual(20, piezas.Length, "La guía de estilo tiene 20 piezas.");

            foreach (KeyValuePair<string, Theme> tema in Temas)
                foreach (PropertyInfo pieza in piezas)
                    Assert.AreEqual(255, ((Color)pieza.GetValue(tema.Value)).A, tema.Key + " no define " + pieza.Name);
        }

        [TestMethod]
        [DataRow("Ciruela")]
        [DataRow("Noche")]
        public void LosTextosSeLeenBien(string nombre)
        {
            Theme t = Temas[nombre];
            Contraste(4.5, t.SidebarText, t.Sidebar, "Texto lateral sobre Lateral");
            Contraste(4.5, t.SidebarText, t.SidebarHover, "Texto lateral sobre Lateral al pasar");
            Contraste(4.5, t.Highlight, t.Sidebar, "Destacado sobre Lateral");
            Contraste(4.5, t.HighlightText, t.Highlight, "Texto destacado sobre Destacado");
            Contraste(4.5, t.PrimaryText, t.Primary, "Texto principal sobre Principal");
            Contraste(4.5, t.PrimaryText, t.PrimaryHover, "Texto principal sobre Principal al pasar");

            foreach (Color estado in new[] { t.Good, t.Warning, t.Bad })
                Contraste(4.5, t.TagText, estado, "Texto de etiqueta");

            foreach (Color fondo in new[] { t.Background, t.Card, t.Selection })
                foreach (Color texto in new[] { t.Text, t.MutedText, t.Primary, t.Good, t.Warning, t.Bad, t.Savings })
                    Contraste(4.5, texto, fondo, "Texto");
        }

        [TestMethod]
        [DataRow("Ciruela")]
        [DataRow("Noche")]
        public void LosContornosSeDistinguen(string nombre)
        {
            Theme t = Temas[nombre];
            Contraste(3, t.Border, t.Background, "Borde de campo sobre Fondo");
            Contraste(3, t.Border, t.Card, "Borde de campo sobre Tarjeta");
        }

        [TestMethod]
        public void CadaNivelDelSemaforoTieneSuColor()
        {
            Theme t = Theme.Ciruela;
            Assert.AreEqual(t.Good, t.OfLevel(Level.Good));
            Assert.AreEqual(t.Warning, t.OfLevel(Level.Warning));
            Assert.AreEqual(t.Bad, t.OfLevel(Level.Over));
            Assert.AreEqual(t.MutedText, t.OfLevel(Level.None));
        }

        [TestMethod]
        public void LaAppEmpiezaEnCiruela()
        {
            Assert.AreSame(Theme.Ciruela, Theme.Current);
        }

        [TestMethod]
        public void AlElegirUnaFila_ElTextoSigueTeniendoSuColor()
        {
            using (DataGridView tabla = Ui.NewGrid())
            {
                Ui.AddGridColumns(tabla, "Importe");
                DataGridViewCell celda = tabla.Rows[tabla.Rows.Add("−12,00 €")].Cells[0];
                Assert.AreEqual(Theme.Current.Text, celda.InheritedStyle.SelectionForeColor);
                Ui.ColorText(celda, Theme.Current.Bad);

                Assert.AreEqual(Theme.Current.Bad, celda.InheritedStyle.ForeColor);
                Assert.AreEqual(Theme.Current.Bad, celda.InheritedStyle.SelectionForeColor);
                Assert.AreEqual(Theme.Current.MutedText, tabla.ColumnHeadersDefaultCellStyle.SelectionForeColor);
            }
        }

        [TestMethod]
        public void OcultarUnaFila_OcultaTambienElContornoDelCampo()
        {
            using (var cuadro = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-4000, 0), ShowInTaskbar = false })
            using (var campo = new TextBox())
            {
                TableLayoutPanel filas = Ui.NewFormGrid(200);
                Label etiqueta = Ui.AddRow(filas, "Correo", campo);
                cuadro.Controls.Add(filas);
                Assert.IsInstanceOfType(campo.Parent, typeof(FieldFrame));
                Assert.AreEqual("Correo", campo.AccessibilityObject.Name, "El lector de pantalla debe decir qué campo es.");
                cuadro.Show();
                Assert.IsTrue(campo.Visible);

                Ui.ShowRow(etiqueta, campo, false);
                Assert.IsFalse(etiqueta.Visible);
                Assert.IsFalse(campo.Parent.Visible);

                Ui.ShowRow(etiqueta, campo, true);
                Assert.IsTrue(etiqueta.Visible);
                Assert.IsTrue(campo.Visible);
            }
        }

        [TestMethod]
        [DataRow(true, true)]
        [DataRow(false, false)]
        public void BotonPrincipal_SeDistingueSiEstaDesactivado(bool activo, bool principal)
        {
            using (var cuadro = new Form { BackColor = Theme.Current.Card })
            using (Button boton = Ui.PrimaryButton("Guardar"))
            {
                cuadro.Controls.Add(boton);
                boton.Size = boton.GetPreferredSize(Size.Empty);
                boton.Enabled = activo;
                Assert.AreEqual((principal ? Theme.Current.Primary : Theme.Current.Selection).ToArgb(), Pixel(boton, 8, boton.Height / 2));
            }
        }

        [TestMethod]
        public void Barra_LlenaLaParteGastadaSinPasarseDelAncho()
        {
            using (var cuadro = new Form { BackColor = Theme.Current.Card })
            using (var barra = new ColorBar { Width = 100, Height = 18 })
            {
                cuadro.Controls.Add(barra);
                barra.Set(0.5, -1, Theme.Current.Good);
                Assert.AreEqual(Theme.Current.Good.ToArgb(), Pixel(barra, 40, 9));
                Assert.AreEqual(Theme.Current.Line.ToArgb(), Pixel(barra, 60, 9));

                barra.Set(1.7, -1, Theme.Current.Bad);
                Assert.AreEqual(Theme.Current.Bad.ToArgb(), Pixel(barra, 90, 9));

                barra.Set(0, -1, Theme.Current.Good);
                Assert.AreEqual(Theme.Current.Line.ToArgb(), Pixel(barra, 5, 9));
            }
        }

        [TestMethod]
        [DataRow("campo")]
        [DataRow("secundario")]
        [DataRow("eliminar")]
        public void ElContorno_SePintaConSuColorEnLosCuatroLados(string cual)
        {
            using (var cuadro = new Form { BackColor = Theme.Current.Card })
            using (Control pieza = cual == "campo" ? new FieldFrame(new TextBox())
                : cual == "secundario" ? (Control)Ui.SecondaryButton("Editar") : Ui.DangerButton("Eliminar"))
            {
                cuadro.Controls.Add(pieza);
                pieza.Size = new Size(120, 34);
                int borde = Theme.Current.Border.ToArgb(), dentro = Theme.Current.Card.ToArgb();
                int w = pieza.Width, h = pieza.Height;
                foreach (Point p in new[] { new Point(0, h / 2), new Point(w - 1, h / 2), new Point(w / 2, 0), new Point(w / 2, h - 1) })
                    Assert.AreEqual(borde, Pixel(pieza, p.X, p.Y), "Borde en " + p);
                foreach (Point p in new[] { new Point(1, h / 2), new Point(w - 2, h / 2), new Point(w / 2, 1), new Point(w / 2, h - 2) })
                    Assert.AreEqual(dentro, Pixel(pieza, p.X, p.Y), "Dentro en " + p);
            }
        }

        [TestMethod]
        public void Barra_MideOchoPixelesYNoParaElTabulador()
        {
            using (var cuadro = new Form { BackColor = Theme.Current.Card })
            using (var barra = new ColorBar { Width = 100, Height = 18 })
            {
                cuadro.Controls.Add(barra);
                barra.Set(1, -1, Theme.Current.Good);
                Assert.AreEqual(8, Enumerable.Range(0, 18).Count(y => Pixel(barra, 50, y) == Theme.Current.Good.ToArgb()));
                Assert.AreEqual(10, Enumerable.Range(0, 18).Count(y => Pixel(barra, 50, y) == Theme.Current.Card.ToArgb()));
                Assert.IsFalse(barra.TabStop);
                Assert.IsFalse(barra.CanSelect);
            }
        }

        private static int Pixel(Control pieza, int x, int y)
        {
            using (var imagen = new Bitmap(pieza.Width, pieza.Height))
            {
                pieza.DrawToBitmap(imagen, new Rectangle(Point.Empty, pieza.Size));
                return imagen.GetPixel(x, y).ToArgb();
            }
        }

        private static void Contraste(double minimo, Color a, Color b, string que)
        {
            double la = Luminancia(a), lb = Luminancia(b);
            double contraste = (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
            Assert.IsTrue(contraste >= minimo,
                que + ": " + ColorTranslator.ToHtml(a) + " sobre " + ColorTranslator.ToHtml(b) + " da " + contraste.ToString("0.00"));
        }

        // Fórmula de las pautas de accesibilidad WCAG.
        private static double Luminancia(Color c)
        {
            return 0.2126 * Canal(c.R) + 0.7152 * Canal(c.G) + 0.0722 * Canal(c.B);
        }

        private static double Canal(byte valor)
        {
            double v = valor / 255.0;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
    }
}
