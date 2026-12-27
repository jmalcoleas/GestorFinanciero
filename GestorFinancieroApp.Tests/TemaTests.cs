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
                Assert.AreEqual(Theme.Current.Text, tabla.ColumnHeadersDefaultCellStyle.SelectionForeColor);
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
