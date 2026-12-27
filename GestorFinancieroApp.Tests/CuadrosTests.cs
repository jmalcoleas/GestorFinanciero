using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GestorFinancieroApp.Tests
{
    [TestClass]
    public class CuadrosTests : ConDatosTemporales
    {
        [TestMethod]
        public void AlVolverDeCrearCuentaAEntrar_NoQuedaNingunError()
        {
            using (var login = new LoginForm())
            {
                Mostrar(login);
                Boton(login, "¿No tienes cuenta? Crear una").PerformClick();
                Campo(login, "Nombre").Text = "Ana";
                Campo(login, "Correo").Text = "ana@test.local";
                Boton(login, "Crear cuenta").PerformClick();
                FormGrid filas = Todos(login).OfType<FormGrid>().Single();
                Assert.AreNotEqual("", filas.ErrorOf(Campo(login, "Contraseña")));

                Boton(login, "Ya tengo cuenta").PerformClick();
                foreach (string campo in new[] { "Correo", "Contraseña" })
                    Assert.AreEqual("", filas.ErrorOf(Campo(login, campo)), campo);
            }
        }

        [TestMethod]
        [DataRow(1999, 12, 31)]
        [DataRow(2101, 1, 1)]
        public void UnaFechaFueraDeRango_SeAvisaEnSuCampoYNoCreaLaCategoria(int año, int mes, int dia)
        {
            User ana = NuevoUsuario("ana@test.local");
            int antes = Repository.GetCategories(ana.Id, "expense").Count;
            using (var cuadro = new TransactionDialog(ana.Id, null, false, "Categoría inventada", new DateTime(año, mes, dia)))
            {
                Mostrar(cuadro);
                Campo(cuadro, "Importe (€)").Text = "12";
                Boton(cuadro, "Guardar").PerformClick();

                FormGrid filas = Todos(cuadro).OfType<FormGrid>().Single();
                var fecha = Todos(cuadro).OfType<DateTimePicker>().Single();
                Assert.AreEqual("La fecha debe estar entre 2000 y 2100.", filas.ErrorOf(fecha));
                Assert.AreEqual(DialogResult.None, cuadro.DialogResult);
                Assert.AreEqual(antes, Repository.GetCategories(ana.Id, "expense").Count);

                fecha.Value = new DateTime(2026, 5, 4);
                Assert.AreEqual("", filas.ErrorOf(fecha));
            }
        }

        [TestMethod]
        public void LaBarraLateral_AbreUnaSolaPaginaYAjustesNoTieneMes()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var ventana = new MainForm(ana))
            {
                Mostrar(ventana); // sin atender mensajes no salen los avisos del inicio
                foreach (string pagina in new[] { "Ahorros", "Ajustes", "Mi mes" })
                {
                    Boton(ventana, pagina).PerformClick();
                    Assert.AreEqual(1, Todos(ventana).OfType<UserControl>().Count(p => p.Visible), pagina);
                    Assert.AreEqual(pagina, Todos(ventana).OfType<SidebarButton>().Single(b => b.Active).Text);
                    Assert.IsTrue(Todos(ventana).OfType<Label>().Any(l => l.Visible && l.Text == pagina), "Título de " + pagina);
                    Assert.AreEqual(pagina != "Ajustes", Boton(ventana, "Hoy").Visible);
                }
            }
        }

        [TestMethod]
        public void AlVolverDeAjustes_SeConservaElMesYSeReleenLosSaldos()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var ventana = new MainForm(ana))
            {
                Mostrar(ventana);
                Boton(ventana, "Mi mes").PerformClick();
                Boton(ventana, "◀").PerformClick();
                string mes = Money.MonthName(DateTime.Today.AddMonths(-1));
                Boton(ventana, "Ajustes").PerformClick();
                Repository.UpdateInitialBalances(ana.Id, 4321.5m, 987.65m);

                Boton(ventana, "Ahorros").PerformClick();
                foreach (string texto in new[] { mes, Money.Format(987.65m) })
                    Assert.IsTrue(Todos(ventana).OfType<Label>().Any(l => l.Visible && l.Text == texto), texto);
                Boton(ventana, "Mi mes").PerformClick();
                foreach (string texto in new[] { mes, Money.Format(4321.5m) })
                    Assert.IsTrue(Todos(ventana).OfType<Label>().Any(l => l.Visible && l.Text == texto), texto);
            }
        }

        [TestMethod]
        public void LosBotonesDelMes_CabenEnteros()
        {
            using (var ventana = new MainForm(NuevoUsuario("ana@test.local")))
            {
                Mostrar(ventana);
                foreach (string texto in new[] { "◀", "▶", "Hoy" })
                {
                    Button boton = Boton(ventana, texto);
                    Assert.IsTrue(boton.Parent.ClientRectangle.Contains(boton.Bounds), texto + ": " + boton.Bounds + " en " + boton.Parent.ClientRectangle);
                    Assert.IsTrue(boton.Parent.Parent.ClientRectangle.Contains(boton.Parent.Bounds), "El grupo del mes no cabe en la cabecera.");
                }
            }
        }

        [TestMethod]
        [DataRow("Mercedes")]
        [DataRow("Montserrat")]
        [DataRow("Guillermo")]
        [DataRow("Juan Carlos")]
        [DataRow("María Fernanda")]
        public void ElSaludo_NoRecortaNombresCorrientes(string nombre)
        {
            User ana = NuevoUsuario("ana@test.local");
            ana.Name = nombre;
            using (var ventana = new MainForm(ana))
            {
                Mostrar(ventana);
                Label saludo = Todos(ventana).OfType<Label>().Single(l => l.Text == "Hola, " + nombre);
                Size texto = TextRenderer.MeasureText(saludo.Text, saludo.Font, new Size(saludo.Width, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                Assert.IsTrue(texto.Width <= saludo.Width && texto.Height <= saludo.Height, texto + " en " + saludo.Size);
            }
        }

        [TestMethod]
        public void Ajustes_MuestraElPerfilYCierraLaSesion()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var ventana = new MainForm(ana))
            {
                Mostrar(ventana);
                Boton(ventana, "Ajustes").PerformClick();
                SettingsPage ajustes = Todos(ventana).OfType<SettingsPage>().Single();
                foreach (string texto in new[] { ana.Name, "ana@test.local" })
                    Assert.IsTrue(Todos(ajustes).OfType<Label>().Any(l => l.Text == texto), texto);
                foreach (string accion in new[] { "Corregir saldos", "Crear código nuevo", "Hacer o recuperar copias" })
                    Assert.IsTrue(Boton(ajustes, accion).Enabled, accion);

                Button[] botones = Todos(ajustes).OfType<Button>().ToArray();
                Assert.AreEqual(1, botones.Select(b => b.Width).Distinct().Count(), "Los botones deben tener el mismo ancho.");
                Assert.AreEqual(1, botones.Select(b => b.PointToScreen(Point.Empty).X).Distinct().Count(), "Y quedar en columna.");
                Assert.IsTrue(botones.All(b => TextRenderer.MeasureText(b.Text, b.Font).Width < b.Width), "Ningún texto se corta.");

                Boton(ajustes, "Cerrar sesión").PerformClick();
                Assert.IsTrue(ventana.LoggedOut);
            }
        }

        [TestMethod]
        [DataRow("ana", "A")]
        [DataRow("  ángel", "Á")]
        [DataRow("🙂 Ana", "🙂")]
        [DataRow("\u200Bana", "A")]
        [DataRow("", "?")]
        public void LaInicial_SaleDelNombre(string nombre, string inicial)
        {
            Assert.AreEqual(inicial, Avatar.InitialOf(nombre));
        }

        private static void Mostrar(Form f)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-4000, 0);
            f.ShowInTaskbar = false;
            f.Show();
        }

        private static IEnumerable<Control> Todos(Control c)
        {
            return c.Controls.Cast<Control>().SelectMany(h => new[] { h }.Concat(Todos(h)));
        }

        private static Button Boton(Control c, string texto)
        {
            return Todos(c).OfType<Button>().Single(b => b.Text == texto);
        }

        private static TextBox Campo(Control c, string nombre)
        {
            return Todos(c).OfType<TextBox>().Single(t => t.AccessibleName == nombre);
        }
    }
}
