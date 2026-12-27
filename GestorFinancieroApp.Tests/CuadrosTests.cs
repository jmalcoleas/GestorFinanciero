using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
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
