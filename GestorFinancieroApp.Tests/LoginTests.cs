using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestorFinancieroApp.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GestorFinancieroApp.Tests
{
    /// <summary>Colocación de la ventana de entrar y crear cuenta.</summary>
    [TestClass]
    public class LoginTests
    {
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void TextosYBotones_QuedanEnLosDosMargenesDeLosCampos(bool crear)
        {
            using (var login = new LoginForm { StartPosition = FormStartPosition.Manual, Location = new Point(-4000, 0), ShowInTaskbar = false })
            {
                login.Show();
                if (crear) Todos(login).OfType<Button>().Single(b => b.Text.StartsWith("¿No tienes cuenta?")).PerformClick();

                AppButton[] botones = Todos(login).OfType<AppButton>().Where(b => b.Visible).ToArray();
                AppButton principal = botones.Single(b => b.Kind == ButtonKind.Primary);
                AppButton[] deTexto = botones.Where(b => b.Kind == ButtonKind.Text).ToArray();
                Assert.AreEqual(crear ? 1 : 2, deTexto.Length);

                int izquierda = Todos(login).OfType<Label>().Where(l => l.Visible && l.Text == "Correo").Min(l => Sitio(login, l).Left);
                foreach (AppButton boton in deTexto)
                    Assert.AreEqual(izquierda, Sitio(login, boton).Left + AppButton.TextInset, boton.Text + " no empieza donde las etiquetas.");

                int derecha = Todos(login).OfType<FieldFrame>().Where(f => f.Visible).Max(f => Sitio(login, f).Right);
                Assert.AreEqual(derecha, Sitio(login, principal).Right, "El botón principal no termina donde los campos.");
                Assert.AreEqual(Sitio(login, principal).Top, Sitio(login, deTexto.Last()).Top, "Los dos botones van en la misma línea.");

                CardPanel tarjeta = Todos(login).OfType<CardPanel>().Single();
                Assert.AreEqual(new Size(2 * tarjeta.Left + tarjeta.Width, 2 * tarjeta.Top + tarjeta.Height), login.ClientSize, "La tarjeta no está centrada.");
            }
        }

        [TestMethod]
        public void ConElTabulador_DespuesDeLaContrasenaVaEntrar()
        {
            using (var login = new LoginForm { StartPosition = FormStartPosition.Manual, Location = new Point(-4000, 0), ShowInTaskbar = false })
            {
                login.Show();
                var orden = new List<string>();
                Control c = Todos(login).OfType<TextBox>().Single(t => t.AccessibleName == "Correo");
                for (int i = 0; i < 5; i++)
                {
                    orden.Add(c is TextBox ? c.AccessibleName : c.Text);
                    do c = login.GetNextControl(c, true); while (c != null && !(c.TabStop && c.CanSelect));
                    if (c == null) break;
                }
                CollectionAssert.AreEqual(new[] { "Correo", "Contraseña", "Entrar", "¿No tienes cuenta? Crear una", "He olvidado mi correo o mi contraseña" }, orden);
            }
        }

        private static Rectangle Sitio(Form f, Control c)
        {
            return f.RectangleToClient(c.Parent.RectangleToScreen(c.Bounds));
        }

        private static IEnumerable<Control> Todos(Control c)
        {
            return c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        }
    }
}
