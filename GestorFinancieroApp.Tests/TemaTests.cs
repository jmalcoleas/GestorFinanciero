using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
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
            Contraste(3, t.Highlight, t.SidebarHover, "Raya de la página abierta y barra de consumo sobre Lateral al pasar");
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
                var filas = new FormGrid(200);
                filas.AddRow("Correo", campo);
                Label etiqueta = filas.Controls.OfType<Label>().First();
                cuadro.Controls.Add(filas);
                Assert.IsInstanceOfType(campo.Parent, typeof(FieldFrame));
                Assert.AreEqual("Correo", campo.AccessibilityObject.Name, "El lector de pantalla debe decir qué campo es.");
                cuadro.Show();
                Assert.IsTrue(campo.Visible);

                filas.ShowRow(campo, false);
                Assert.IsFalse(etiqueta.Visible);
                Assert.IsFalse(campo.Parent.Visible);

                filas.ShowRow(campo, true);
                Assert.IsTrue(etiqueta.Visible);
                Assert.IsTrue(campo.Visible);
            }
        }

        [TestMethod]
        public void ErrorDeUnCampo_SaleDebajoYSeQuitaAlCorregirlo()
        {
            using (var cuadro = new Form { BackColor = Theme.Current.Card, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, 0), ShowInTaskbar = false })
            using (var campo = new TextBox())
            {
                var filas = new FormGrid(200);
                filas.AddRow("Correo", campo);
                cuadro.Controls.Add(filas);
                cuadro.Show();

                filas.ShowError(campo, "Escribe un correo válido.");
                Label aviso = filas.Controls.OfType<Label>().Single(l => l.Text == "Escribe un correo válido.");
                Assert.IsTrue(aviso.Visible);
                Assert.IsTrue(aviso.Top >= campo.Parent.Bottom, "El error va debajo del campo.");
                Assert.AreEqual(Theme.Current.Bad, aviso.ForeColor);
                Assert.AreEqual(Theme.Current.Bad.ToArgb(), Pixel(campo.Parent, 0, campo.Parent.Height / 2));
                Assert.AreEqual("Escribe un correo válido.", campo.AccessibleDescription);

                campo.Text = "ana@example.com";
                Assert.AreEqual("", filas.ErrorOf(campo));
                Assert.IsFalse(aviso.Visible);
                Assert.IsNull(campo.AccessibleDescription);
                Assert.AreNotEqual(Theme.Current.Bad.ToArgb(), Pixel(campo.Parent, 0, campo.Parent.Height / 2));
            }
        }

        [TestMethod]
        [DataRow("1500,50", true)]
        [DataRow("0", true)]
        [DataRow("", false)]
        [DataRow("-1", false)]
        [DataRow("mucho", false)]
        public void SaldoDePartida_ExplicaElErrorEnSuCampo(string texto, bool vale)
        {
            using (var campo = new TextBox { Text = texto })
            using (var filas = new FormGrid(200))
            {
                filas.AddRow("Dinero ahorrado (€)", campo);
                decimal valor;
                Assert.AreEqual(vale, Ui.ReadBalance(filas, campo, out valor));
                Assert.AreEqual(vale, filas.ErrorOf(campo).Length == 0);
            }
        }

        [TestMethod]
        [DataRow(true, "Cancelar")]
        [DataRow(false, "Seguir")]
        public void Pregunta_IntroNoConfirmaLoQueBorra(bool borra, string conIntro)
        {
            using (var aviso = new NoticeDialog("Título", "¿Seguro?", "Seguir", "Cancelar", borra))
            {
                Assert.AreEqual(conIntro, ((Button)aviso.AcceptButton).Text);
                Assert.AreSame((Control)aviso.AcceptButton, aviso.ActiveControl);
                Assert.AreEqual(DialogResult.Cancel, ((Button)aviso.CancelButton).DialogResult);
                Assert.AreEqual("¿Seguro?", aviso.AccessibleDescription);
            }
        }

        [TestMethod]
        public void Aviso_CreceConElTextoYParteLasRutasLargas()
        {
            using (var corto = new NoticeDialog("Título", "Hecho.", "Entendido", null, false))
            using (var largo = new NoticeDialog("Título", "Copia guardada en:\n\nC:\\" + new string('x', 240), "Entendido", null, false))
            {
                foreach (Form f in new Form[] { corto, largo })
                {
                    f.StartPosition = FormStartPosition.Manual;
                    f.Location = new Point(-4000, 0);
                    f.Show();
                }
                Assert.IsTrue(largo.Height > corto.Height + 60, "Una ruta larga necesita varias líneas.");
                Assert.AreEqual(corto.Width, largo.Width);
                Assert.IsTrue(corto.ClientSize.Width >= 420, "El aviso tiene que dejar sitio al texto.");
                foreach (Form f in new Form[] { corto, largo })
                {
                    var boton = (Button)f.AcceptButton;
                    Rectangle sitio = f.RectangleToClient(boton.Parent.RectangleToScreen(boton.Bounds));
                    Assert.IsTrue(f.ClientRectangle.Contains(sitio), "El botón se sale del aviso: " + sitio);
                }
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
        [DataRow("Ciruela")]
        [DataRow("Noche")]
        public void PaginaAbierta_SeDistingueDeLaOpcionConElRatonEncima(string nombre)
        {
            Theme t = Temas[nombre];
            Theme.Current = t;
            try
            {
                using (var cuadro = new Form { BackColor = t.Sidebar })
                using (var opcion = new SidebarButton("Mi mes", "\uE787") { Width = 200 })
                {
                    cuadro.Controls.Add(opcion);
                    int lateral = t.Sidebar.ToArgb(), encima = t.SidebarHover.ToArgb(), raya = t.Highlight.ToArgb();
                    int medio = opcion.Height / 2;
                    Assert.AreEqual(lateral, Pixel(opcion, 0, medio));
                    Assert.AreEqual(lateral, Pixel(opcion, 190, medio));
                    Assert.IsTrue(TieneDibujo(opcion, 16, 50, lateral), "Falta el icono.");
                    Assert.IsTrue(TieneDibujo(opcion, 58, 150, lateral), "Falta el texto.");

                    Raton(opcion, "OnMouseEnter");
                    Assert.AreEqual(encima, Pixel(opcion, 0, medio), "Con el ratón encima no lleva raya.");
                    Assert.AreEqual(encima, Pixel(opcion, 190, medio));
                    int[] textoNormal = Zona(opcion, 58, 150);

                    Raton(opcion, "OnMouseLeave");
                    opcion.Active = true;
                    CollectionAssert.AreNotEqual(textoNormal, Zona(opcion, 58, 150), "La página abierta va en seminegrita.");
                    foreach (int y in new[] { 0, medio, opcion.Height - 1 })
                    {
                        Assert.AreEqual(raya, Pixel(opcion, 0, y));
                        Assert.AreEqual(raya, Pixel(opcion, 3, y));
                        Assert.AreEqual(encima, Pixel(opcion, 4, y));
                    }
                    Assert.AreEqual(encima, Pixel(opcion, 190, medio));
                    Assert.AreEqual("Página abierta", opcion.AccessibleDescription);

                    opcion.Active = false;
                    Assert.AreEqual(lateral, Pixel(opcion, 0, medio));
                    Assert.IsNull(opcion.AccessibleDescription);
                }
            }
            finally { Theme.Current = Theme.Ciruela; }
        }

        [TestMethod]
        public void ContornoDelTeclado_NoPisaLaRayaDeLaPaginaAbierta()
        {
            Theme t = Theme.Current;
            using (var cuadro = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-4000, 0), ShowInTaskbar = false })
            using (var opcion = new SidebarButton("Mi mes", "\uE787") { Width = 200, Active = true })
            {
                cuadro.Controls.Add(opcion);
                cuadro.Show();
                opcion.Focus();
                SendMessage(opcion.Handle, WM_UPDATEUISTATE, (IntPtr)MostrarFoco, IntPtr.Zero);

                int medio = opcion.Height / 2;
                for (int x = 0; x < 4; x++) Assert.AreEqual(t.Highlight.ToArgb(), Pixel(opcion, x, medio), "Raya en " + x);
                for (int x = 4; x < 7; x++) Assert.AreEqual(t.SidebarHover.ToArgb(), Pixel(opcion, x, medio), "Separación en " + x);
                Assert.AreEqual(t.SidebarText.ToArgb(), Pixel(opcion, 7, medio), "Falta el contorno.");
            }
        }

        [TestMethod]
        [DataRow("En la cuenta, con todos los meses: ", 2340)]
        [DataRow("En la cuenta, con todos los meses: ", -2340)]
        [DataRow("Has gastado 1.234.567,00 € de ", 1234567)]
        public void SiUnaFraseNoCabe_ElImportePasaEnteroALaLineaSiguiente(string frase, int cantidad)
        {
            string importe = Money.Format(cantidad);
            using (var texto = new AmountLabel { Font = Ui.Base, Text = frase + importe })
            {
                Size entera = texto.GetPreferredSize(Size.Empty);
                Assert.AreEqual(frase + importe, texto.Fit(entera.Width));
                Assert.AreEqual(frase.TrimEnd() + "\n" + importe, texto.Fit(entera.Width - 1));

                Size partida = texto.GetPreferredSize(new Size(entera.Width - 1, 0));
                Assert.IsTrue(partida.Width < entera.Width && partida.Height > entera.Height, partida + " y " + entera);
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

        // Windows solo enseña el contorno cuando se usa el teclado: este mensaje es el que lo avisa.
        private const int WM_UPDATEUISTATE = 0x128, MostrarFoco = 0x10002;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr ventana, int mensaje, IntPtr w, IntPtr l);

        private static void Raton(Control pieza, string aviso)
        {
            typeof(Control).GetMethod(aviso, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(pieza, new object[] { EventArgs.Empty });
        }

        private static bool TieneDibujo(Control pieza, int desde, int hasta, int fondo)
        {
            return Zona(pieza, desde, hasta).Any(color => color != fondo);
        }

        private static int[] Zona(Control pieza, int desde, int hasta)
        {
            using (var imagen = new Bitmap(pieza.Width, pieza.Height))
            {
                pieza.DrawToBitmap(imagen, new Rectangle(Point.Empty, pieza.Size));
                return Enumerable.Range(desde, hasta - desde).SelectMany(x => Enumerable.Range(0, pieza.Height).Select(y => imagen.GetPixel(x, y).ToArgb())).ToArray();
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
