using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>Página Ajustes: perfil, saldos de partida, código de recuperación, copias de seguridad y sesión.</summary>
    internal sealed class SettingsPage : UserControl
    {
        private const int AvatarSize = 48;

        private readonly User _user;
        private readonly Label _lblBalances = Help("");

        /// <summary>Se lanza al cerrar sesión, o al recuperar una copia, porque hay que volver a entrar.</summary>
        public event Action SessionEnded;

        public SettingsPage(User user)
        {
            _user = user;
            Dock = DockStyle.Fill;

            var balances = Ui.SecondaryButton("Corregir saldos");
            var recovery = Ui.SecondaryButton("Crear código nuevo");
            var backups = Ui.SecondaryButton("Hacer o recuperar copias");
            var logout = Ui.DangerButton("Cerrar sesión");
            SameWidth(balances, recovery, backups, logout);
            balances.Click += (s, e) => EditInitialBalances();
            recovery.Click += (s, e) => ReplaceRecoveryCode();
            backups.Click += (s, e) => OpenBackups();
            logout.Click += (s, e) => EndSession();

            ShowBalances();
            var blocks = NewTable();
            blocks.Dock = DockStyle.Top;
            blocks.Margin = Padding.Empty;
            AddBlock(blocks, "Perfil", Profile());
            AddBlock(blocks, "Dinero y seguridad",
                Setting("Saldos de partida", _lblBalances, balances),
                Setting("Código de recuperación", Help("Para volver a entrar si olvidas tu correo o tu contraseña."), recovery),
                Setting("Copias de seguridad", Help("Guarda tus datos en un archivo o recupera una copia anterior."), backups));
            AddBlock(blocks, "Sesión", Setting("Cerrar sesión", Help("Vuelve a la pantalla de entrada. Tus datos se quedan guardados."), logout));
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            WindowsTheme.FollowScrollBars(scroll);
            scroll.Controls.Add(blocks);
            Controls.Add(scroll);
            Controls.Add(Ui.Header(Ui.PageTitle("Ajustes")));
        }

        // ------------------------------------------------------------------ Construcción de la interfaz

        private static TableLayoutPanel NewTable()
        {
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 0 };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return t;
        }

        private static void AddRow(TableLayoutPanel t, Control c)
        {
            c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(c, 0, t.RowCount++);
        }

        /// <summary>Tarjeta con un título y sus filas, separadas por una línea fina.</summary>
        private static void AddBlock(TableLayoutPanel blocks, string title, params Control[] rows)
        {
            var content = NewTable();
            content.Dock = DockStyle.Top;
            AddRow(content, new Label { Text = title, Font = Ui.CardFigure, AutoSize = true, Margin = new Padding(0, 0, 0, 4) });
            for (int i = 0; i < rows.Length; i++)
            {
                if (i > 0) AddRow(content, new Label { AutoSize = false, Height = 1, BackColor = Theme.Current.Line, Margin = Padding.Empty });
                AddRow(content, rows[i]);
            }

            var card = new CardPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(16, 12, 16, 8),
                Margin = new Padding(0, 0, 0, 12)
            };
            card.Controls.Add(content);
            AddRow(blocks, card);
        }

        /// <summary>Da a todos los botones el ancho del más largo, para que queden en columna.</summary>
        private static void SameWidth(params Button[] buttons)
        {
            foreach (Button b in buttons) b.Font = Ui.Base; // la letra con la que se van a medir y a ver
            Size size = new Size(buttons.Max(b => b.PreferredSize.Width), buttons[0].PreferredSize.Height);
            foreach (Button b in buttons)
            {
                b.AutoSize = false;
                b.Size = size;
            }
        }

        /// <summary>Fila con el nombre del ajuste, para qué sirve y su botón a la derecha.</summary>
        private static Control Setting(string name, Label help, Button button)
        {
            var row = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 8, 0, 8) };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.Controls.Add(TwoLines(name, help), 0, 0);
            button.Anchor = AnchorStyles.Right;
            button.Margin = new Padding(12, 0, 0, 0);
            button.AccessibleDescription = help.Text; // para el lector de pantalla
            row.Controls.Add(button, 1, 0);
            return row;
        }

        private Control Profile()
        {
            var row = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 8, 0, 8) };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.Controls.Add(new Avatar(_user.Name) { Size = new Size(AvatarSize, AvatarSize), Margin = new Padding(0, 0, 12, 0) }, 0, 0);
            row.Controls.Add(TwoLines(_user.Name, Help(_user.Email)), 1, 0);
            return row;
        }

        // Lo que ha escrito el usuario puede ser largo o llevar «&»: se recorta con puntos y se muestra tal cual.
        private static Control TwoLines(string first, Label second)
        {
            var lines = NewTable();
            lines.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            lines.Margin = Padding.Empty;
            AddRow(lines, Line(first, Ui.Base, Theme.Current.Text));
            AddRow(lines, second);
            return lines;
        }

        private static Label Help(string text)
        {
            return Line(text, Ui.Small, Theme.Current.MutedText);
        }

        private static Label Line(string text, Font font, Color color)
        {
            return new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                AutoSize = false,
                Height = font.Height + 3,
                AutoEllipsis = true,
                UseMnemonic = false,
                Margin = Padding.Empty
            };
        }

        // ------------------------------------------------------------------ Acciones

        private void EndSession()
        {
            if (SessionEnded != null) SessionEnded();
        }

        private void EditInitialBalances()
        {
            using (var dlg = new BalancesDialog(_user))
                if (dlg.ShowDialog(this) == DialogResult.OK &&
                    Ui.Guard(this, () => Repository.UpdateInitialBalances(_user.Id, dlg.InitialBalance, dlg.InitialSavings)))
                {
                    _user.InitialBalance = dlg.InitialBalance;
                    _user.InitialSavings = dlg.InitialSavings;
                    ShowBalances(); // las otras páginas leen los totales al abrirlas
                }
        }

        private void ShowBalances()
        {
            _lblBalances.Text = "Empezaste con " + Money.Format(_user.InitialBalance) + " en la cuenta y " +
                                Money.Format(_user.InitialSavings) + " ahorrados.";
        }

        /// <summary>Crea otro código. Pide antes la contraseña, por si alguien usa la sesión de otra persona.</summary>
        private void ReplaceRecoveryCode()
        {
            string password;
            using (var ask = new CurrentPasswordDialog(_user, "Crear otro código de recuperación",
                "Escribe tu contraseña actual para crear un código nuevo. Si ya tienes uno, dejará de valer cuando " +
                "confirmes que has guardado el nuevo."))
            {
                if (ask.ShowDialog(this) != DialogResult.OK) return;
                password = ask.Password;
            }

            string code = null;
            bool hadCode = false;
            if (!Ui.Guard(this, () =>
            {
                hadCode = Repository.HasRecoveryCode(_user.Id);
                code = Repository.NewRecoveryCode();
            })) return;
            using (var dlg = new RecoveryCodeDialog(code, hadCode, () => Repository.ReplaceRecoveryCode(_user.Id, code, password)))
                dlg.ShowDialog(this);
        }

        private void OpenBackups()
        {
            using (var dlg = new BackupDialog())
            {
                dlg.ShowDialog(this);
                if (!dlg.Restored) return;
            }
            // Los datos ya son otros: hay que volver a entrar con una cuenta de la copia.
            EndSession();
        }
    }
}
