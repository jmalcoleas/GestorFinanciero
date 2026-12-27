using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.Security;

namespace GestorFinancieroApp.Data
{
    /// <summary>
    /// Acceso a datos. Todas las consultas están parametrizadas y limitadas al usuario, y todo lo que se guarda
    /// se comprueba antes aquí, aunque la pantalla ya lo haya hecho.
    /// </summary>
    internal static class Repository
    {
        private static readonly string[] DefaultExpense =
            { "Alimentación", "Transporte", "Ocio", "Cenas", "Vivienda", "Salud" };
        private static readonly string[] DefaultIncome = { "Salario", "Freelance", "Otros ingresos" };

        private static SQLiteConnection Open()
        {
            var cn = new SQLiteConnection(Db.ConnectionString);
            cn.Open();
            return cn;
        }

        // Parámetros como pares nombre/valor alternados. Los importes van como números y las fechas como texto ISO.
        private static SQLiteCommand Cmd(SQLiteConnection cn, string sql, params object[] kv)
        {
            var cmd = new SQLiteCommand(sql, cn);
            for (int i = 0; i < kv.Length; i += 2)
            {
                object v = kv[i + 1];
                if (v is decimal) v = (double)(decimal)v;
                else if (v is DateTime) v = ((DateTime)v).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                cmd.Parameters.AddWithValue((string)kv[i], v ?? DBNull.Value);
            }
            return cmd;
        }

        private static string NullIfEmpty(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        private static decimal Dec(SQLiteDataReader r, int i)
        {
            return r.IsDBNull(i) ? 0m : Math.Round(Convert.ToDecimal(r.GetValue(i), CultureInfo.InvariantCulture), 2, MidpointRounding.AwayFromZero);
        }

        private static DateTime Day(SQLiteDataReader r, int i)
        {
            return DateTime.ParseExact(r.GetString(i).Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private static long LastId(SQLiteConnection cn)
        {
            using (var cmd = new SQLiteCommand("SELECT last_insert_rowid()", cn))
                return Convert.ToInt64(cmd.ExecuteScalar());
        }

        /// <summary>Comprueba que la categoría existe y es de este usuario. Devuelve su tipo.</summary>
        private static string RequireCategory(SQLiteConnection cn, int userId, int categoryId)
        {
            using (var cmd = Cmd(cn, "SELECT type FROM categories WHERE id = @c AND user_id = @u", "@c", categoryId, "@u", userId))
            {
                var type = cmd.ExecuteScalar() as string;
                if (type == null) throw new UserException("Esa categoría no existe en tu cuenta.");
                return type;
            }
        }

        private static void ValidateTransaction(SQLiteConnection cn, int userId, int categoryId, DateTime date,
            decimal amount, decimal savings, string description)
        {
            Validation.Amount(amount);
            Validation.Date(date);
            Validation.Description(description);
            Validation.Savings(savings, amount, RequireCategory(cn, userId, categoryId) == "income");
        }

        // ------------------------------------------------------------ Usuarios

        public static bool EmailExists(string email)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn, "SELECT COUNT(*) FROM users WHERE email = @e", "@e", email))
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        private const string UserColumns = "id, name, email, password_hash, initial_balance, initial_savings";

        public static User FindUserByEmail(string email)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn, "SELECT " + UserColumns + " FROM users WHERE email = @e AND is_active = 1", "@e", email))
            using (var r = cmd.ExecuteReader())
                return r.Read() ? ReadUser(r) : null;
        }

        private static User ReadUser(SQLiteDataReader r)
        {
            return new User
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                Email = r.GetString(2),
                PasswordHash = r.GetString(3),
                InitialBalance = Dec(r, 4),
                InitialSavings = Dec(r, 5)
            };
        }

        public static User CreateUser(string name, string email, string passwordHash, decimal initialBalance, decimal initialSavings)
        {
            Validation.Name(name, "El nombre");
            Validation.Email(email);
            Validation.Balance(initialBalance);
            Validation.Balance(initialSavings);
            if (string.IsNullOrEmpty(passwordHash)) throw new ArgumentException("Falta la contraseña protegida.", "passwordHash");
            if (EmailExists(email)) throw new UserException("Ya existe una cuenta con ese correo.");

            using (var cn = Open())
            using (var tx = cn.BeginTransaction())
            {
                int id;
                using (var cmd = Cmd(cn,
                    "INSERT INTO users (name, email, password_hash, initial_balance, initial_savings) VALUES (@n, @e, @p, @b, @s)",
                    "@n", name, "@e", email, "@p", passwordHash, "@b", initialBalance, "@s", initialSavings))
                {
                    cmd.Transaction = tx;
                    cmd.ExecuteNonQuery();
                    id = (int)LastId(cn);
                }

                InsertDefaults(cn, tx, id, DefaultExpense, "expense");
                InsertDefaults(cn, tx, id, DefaultIncome, "income");
                tx.Commit();
                return new User
                {
                    Id = id, Name = name, Email = email,
                    InitialBalance = initialBalance, InitialSavings = initialSavings
                };
            }
        }

        private static void InsertDefaults(SQLiteConnection cn, SQLiteTransaction tx, int userId, string[] names, string type)
        {
            foreach (string n in names)
                using (var cmd = Cmd(cn, "INSERT INTO categories (name, type, user_id) VALUES (@n, @t, @u)",
                    "@n", n, "@t", type, "@u", userId))
                {
                    cmd.Transaction = tx;
                    cmd.ExecuteNonQuery();
                }
        }

        /// <summary>
        /// Renueva la protección de la contraseña de un usuario que acaba de entrar. Si entretanto se ha cambiado
        /// desde otra ventana, no hace nada: la nueva no se puede pisar con la antigua.
        /// </summary>
        public static void UpdatePasswordHash(int userId, string previousHash, string passwordHash)
        {
            if (string.IsNullOrEmpty(passwordHash)) throw new ArgumentException("Falta la contraseña protegida.", "passwordHash");
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "UPDATE users SET password_hash = @p, updated_at = CURRENT_TIMESTAMP WHERE id = @u AND password_hash = @old",
                "@p", passwordHash, "@u", userId, "@old", previousHash))
                cmd.ExecuteNonQuery();
        }

        // Un identificador sin su secreto protegido no es un código: no serviría para entrar.
        private const string HasCode = "(recovery_id IS NOT NULL AND COALESCE(recovery_hash, '') LIKE 'v1$%$%$%')";

        public static bool HasRecoveryCode(int userId)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn, "SELECT COUNT(*) FROM users WHERE id = @u AND " + HasCode, "@u", userId))
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        /// <summary>Prepara un código de recuperación para mostrarlo. No vale hasta que se guarda.</summary>
        public static string NewRecoveryCode()
        {
            return NewRecoveryCode(RecoveryCode.Generate);
        }

        internal static string NewRecoveryCode(Func<string> generate)
        {
            using (var cn = Open())
                while (true)
                {
                    string code = generate(), id, secret;
                    if (!RecoveryCode.TryParse(code, out id, out secret)) throw InvalidRecoveryCode();
                    if (!RecoveryIdExists(cn, id)) return code; // el identificador no se puede repetir entre cuentas
                }
        }

        /// <summary>Guarda protegido el primer código de recuperación del usuario.</summary>
        /// <param name="passwordHash">
        /// El que tenía la cuenta al mostrar el código. Si la contraseña ha cambiado, un cuadro que se quedó abierto
        /// en otra ventana ya no puede activar su código.
        /// </param>
        /// <returns>false si la cuenta ya tenía un código o ha cambiado: se conserva lo que había.</returns>
        public static bool SaveRecoveryCode(int userId, string code, string passwordHash)
        {
            return StoreRecoveryCode(userId, code, "password_hash = @p AND NOT " + HasCode, "@p", passwordHash);
        }

        /// <summary>Guarda otro código de recuperación, y el anterior deja de servir. Exige la contraseña actual.</summary>
        /// <returns>false si la contraseña no es correcta: no cambia nada.</returns>
        public static bool ReplaceRecoveryCode(int userId, string code, string currentPassword)
        {
            string stored = PasswordHashOf(userId);
            return PasswordHasher.Verify(currentPassword, stored) &&
                   StoreRecoveryCode(userId, code, "password_hash = @p", "@p", stored);
        }

        private static bool StoreRecoveryCode(int userId, string code, string condition, params object[] conditionValues)
        {
            string id, secret;
            if (!RecoveryCode.TryParse(code, out id, out secret)) throw InvalidRecoveryCode();
            var values = new List<object> { "@i", id, "@h", PasswordHasher.Hash(secret), "@u", userId };
            values.AddRange(conditionValues);
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "UPDATE users SET recovery_id = @i, recovery_hash = @h, updated_at = CURRENT_TIMESTAMP " +
                "WHERE id = @u AND is_active = 1 AND " + condition, values.ToArray()))
                return cmd.ExecuteNonQuery() > 0;
        }

        /// <summary>Comprueba la contraseña de quien ya ha entrado, antes de un cambio delicado.</summary>
        public static bool CheckPassword(int userId, string password)
        {
            return PasswordHasher.Verify(password, PasswordHashOf(userId));
        }

        internal static string PasswordHashOf(int userId)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn, "SELECT password_hash FROM users WHERE id = @u AND is_active = 1", "@u", userId))
                return cmd.ExecuteScalar() as string;
        }

        private static ArgumentException InvalidRecoveryCode()
        {
            return new ArgumentException("Código de recuperación mal formado.");
        }

        private static bool RecoveryIdExists(SQLiteConnection cn, string id)
        {
            using (var cmd = Cmd(cn, "SELECT COUNT(*) FROM users WHERE recovery_id = @i", "@i", id))
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        /// <summary>Busca la cuenta de un código de recuperación. No lo gasta.</summary>
        /// <returns>El usuario, o null si el código no es correcto.</returns>
        public static User FindUserByRecoveryCode(string code)
        {
            string stored;
            return FindUserByRecoveryCode(code, out stored);
        }

        private static User FindUserByRecoveryCode(string code, out string stored)
        {
            stored = null;
            string id, secret;
            if (!RecoveryCode.TryParse(code, out id, out secret)) return null;

            User found = null;
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "SELECT " + UserColumns + ", recovery_hash FROM users WHERE recovery_id = @i AND is_active = 1", "@i", id))
            using (var r = cmd.ExecuteReader())
                if (r.Read())
                {
                    found = ReadUser(r);
                    found.PasswordHash = null; // aquí no hace falta
                    stored = r.IsDBNull(6) ? null : r.GetString(6);
                }

            // Si no hay ninguna cuenta se comprueba igual contra una de relleno, para que tarde lo mismo.
            return PasswordHasher.Verify(secret, stored ?? PasswordHasher.Dummy) ? found : null;
        }

        /// <summary>
        /// Pone una contraseña nueva con un código de recuperación y lo gasta. Las dos cosas van en la misma orden, y
        /// solo si el código guardado sigue siendo el comprobado: ni se queda a medias ni sirve dos veces.
        /// </summary>
        /// <returns>El usuario, o null si el código no vale: no cambia nada.</returns>
        public static User RecoverAccount(string code, string newPasswordHash)
        {
            if (string.IsNullOrEmpty(newPasswordHash)) throw new ArgumentException("Falta la contraseña protegida.", "newPasswordHash");
            string stored;
            User found = FindUserByRecoveryCode(code, out stored);
            if (found == null) return null;
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "UPDATE users SET password_hash = @p, recovery_id = NULL, recovery_hash = NULL, updated_at = CURRENT_TIMESTAMP " +
                "WHERE id = @u AND is_active = 1 AND recovery_hash = @h", "@p", newPasswordHash, "@u", found.Id, "@h", stored))
                return cmd.ExecuteNonQuery() > 0 ? found : null;
        }

        public static void UpdateInitialBalances(int userId, decimal initialBalance, decimal initialSavings)
        {
            Validation.Balance(initialBalance);
            Validation.Balance(initialSavings);
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "UPDATE users SET initial_balance = @b, initial_savings = @s, updated_at = CURRENT_TIMESTAMP WHERE id = @u",
                "@b", initialBalance, "@s", initialSavings, "@u", userId))
                cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Saldos acumulados de todos los meses: cuenta = saldo inicial + ingresos que llegan a la cuenta - gastos;
        /// ahorros = ahorros iniciales + todo lo destinado a ahorros desde los ingresos.
        /// </summary>
        public static void GetTotals(int userId, out decimal account, out decimal savings)
        {
            account = 0;
            savings = 0;
            using (var cn = Open())
            using (var cmd = Cmd(cn, @"
SELECT u.initial_balance + COALESCE(SUM(CASE WHEN c.type = 'income' THEN t.amount - t.savings_amount
                                             WHEN c.type = 'expense' THEN -t.amount END), 0),
       u.initial_savings + COALESCE(SUM(CASE WHEN c.type = 'income' THEN t.savings_amount END), 0)
FROM users u
LEFT JOIN transactions t ON t.user_id = u.id AND t.is_active = 1
LEFT JOIN categories c ON c.id = t.category_id
WHERE u.id = @u
GROUP BY u.id", "@u", userId))
            using (var r = cmd.ExecuteReader())
                if (r.Read())
                {
                    account = Dec(r, 0);
                    savings = Dec(r, 1);
                }
        }

        public static bool IsIncomePromptSkipped(int userId, int year, int month)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "SELECT COUNT(*) FROM income_prompt_skips WHERE user_id = @u AND [year] = @y AND [month] = @m",
                "@u", userId, "@y", year, "@m", month))
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public static void SkipIncomePrompt(int userId, int year, int month)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "INSERT OR IGNORE INTO income_prompt_skips (user_id, [year], [month]) VALUES (@u, @y, @m)",
                "@u", userId, "@y", year, "@m", month))
                cmd.ExecuteNonQuery();
        }

        // ---------------------------------------------------------- Categorías

        public static List<Category> GetCategories(int userId, string type)
        {
            var list = new List<Category>();
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "SELECT id, name, type FROM categories WHERE user_id = @u AND type = @t AND is_active = 1 ORDER BY name COLLATE NOCASE",
                "@u", userId, "@t", type))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    list.Add(new Category { Id = r.GetInt32(0), Name = r.GetString(1), Type = r.GetString(2) });
            return list;
        }

        /// <summary>Devuelve la categoría con ese nombre y tipo; si no existe, la crea (o la reactiva).</summary>
        public static int GetOrCreateCategory(int userId, string name, string type)
        {
            Validation.Name(name, "La categoría");
            if (type != "income" && type != "expense") throw new ArgumentException("Tipo de categoría desconocido.", "type");
            name = name.Trim();
            using (var cn = Open())
            {
                int id = 0;
                bool active = true;
                using (var cmd = Cmd(cn,
                    "SELECT id, is_active FROM categories WHERE user_id = @u AND type = @t AND name = @n COLLATE NOCASE LIMIT 1",
                    "@u", userId, "@t", type, "@n", name))
                using (var r = cmd.ExecuteReader())
                    if (r.Read())
                    {
                        id = r.GetInt32(0);
                        active = r.GetInt32(1) != 0;
                    }

                if (id == 0)
                {
                    using (var cmd = Cmd(cn, "INSERT INTO categories (name, type, user_id) VALUES (@n, @t, @u)",
                        "@n", name, "@t", type, "@u", userId))
                        cmd.ExecuteNonQuery();
                    return (int)LastId(cn);
                }

                if (!active)
                    using (var cmd = Cmd(cn,
                        "UPDATE categories SET is_active = 1, updated_at = CURRENT_TIMESTAMP WHERE id = @id", "@id", id))
                        cmd.ExecuteNonQuery();
                return id;
            }
        }

        // -------------------------------------------------------- Transacciones

        public static List<TransactionRow> GetTransactions(int userId, int year, int month)
        {
            var from = new DateTime(year, month, 1);
            var list = new List<TransactionRow>();
            using (var cn = Open())
            using (var cmd = Cmd(cn, @"
SELECT t.id, t.date, t.description, t.amount, t.category_id, c.name, c.type, t.savings_amount
FROM transactions t JOIN categories c ON c.id = t.category_id
WHERE t.user_id = @u AND t.is_active = 1 AND t.date >= @from AND t.date < @to
ORDER BY t.date DESC, t.id DESC",
                "@u", userId, "@from", from, "@to", from.AddMonths(1)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    list.Add(new TransactionRow
                    {
                        Id = r.GetInt32(0),
                        Date = Day(r, 1),
                        Description = r.IsDBNull(2) ? "" : r.GetString(2),
                        Amount = Dec(r, 3),
                        CategoryId = r.GetInt32(4),
                        CategoryName = r.GetString(5),
                        Type = r.GetString(6),
                        Savings = Dec(r, 7)
                    });
            return list;
        }

        /// <param name="savings">Parte del importe que va a ahorros (solo tiene sentido en ingresos).</param>
        public static void AddTransaction(int userId, int categoryId, DateTime date, decimal amount, decimal savings, string description)
        {
            using (var cn = Open())
            {
                ValidateTransaction(cn, userId, categoryId, date, amount, savings, description);
                using (var cmd = Cmd(cn,
                    "INSERT INTO transactions (amount, savings_amount, date, description, category_id, user_id) " +
                    "VALUES (@a, @sv, @d, @desc, @c, @u)",
                    "@a", amount, "@sv", savings, "@d", date.Date, "@desc", NullIfEmpty(description), "@c", categoryId, "@u", userId))
                    cmd.ExecuteNonQuery();
            }
        }

        public static void UpdateTransaction(int userId, int id, int categoryId, DateTime date, decimal amount, decimal savings, string description)
        {
            using (var cn = Open())
            {
                ValidateTransaction(cn, userId, categoryId, date, amount, savings, description);
                using (var cmd = Cmd(cn, @"
UPDATE transactions
SET amount = @a, savings_amount = @sv, date = @d, description = @desc, category_id = @c, updated_at = CURRENT_TIMESTAMP
WHERE id = @id AND user_id = @u AND is_active = 1",
                "@a", amount, "@sv", savings, "@d", date.Date, "@desc", NullIfEmpty(description), "@c", categoryId, "@id", id, "@u", userId))
                    if (cmd.ExecuteNonQuery() == 0) throw new UserException("Ese movimiento ya no existe.");
            }
        }

        /// <summary>Borrado lógico: la fila se conserva con is_active = 0.</summary>
        public static void DeleteTransaction(int userId, int id)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "UPDATE transactions SET is_active = 0, updated_at = CURRENT_TIMESTAMP WHERE id = @id AND user_id = @u",
                "@id", id, "@u", userId))
                cmd.ExecuteNonQuery();
        }

        public static void GetSummary(int userId, int year, int month, out decimal income, out decimal savings, out decimal expenses)
        {
            var from = new DateTime(year, month, 1);
            income = 0;
            savings = 0;
            expenses = 0;
            using (var cn = Open())
            using (var cmd = Cmd(cn, @"
SELECT c.type, SUM(t.amount), SUM(t.savings_amount)
FROM transactions t JOIN categories c ON c.id = t.category_id
WHERE t.user_id = @u AND t.is_active = 1 AND t.date >= @from AND t.date < @to
GROUP BY c.type",
                "@u", userId, "@from", from, "@to", from.AddMonths(1)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    if (r.GetString(0) == "income")
                    {
                        income = Dec(r, 1);
                        savings = Dec(r, 2);
                    }
                    else expenses = Dec(r, 1);
                }
        }

        // ---------------------------------------------------------- Presupuestos

        public static List<BudgetRow> GetBudgets(int userId, int year, int month)
        {
            var from = new DateTime(year, month, 1);
            var list = new List<BudgetRow>();
            using (var cn = Open())
            using (var cmd = Cmd(cn, @"
SELECT b.id, b.category_id, c.name, b.amount,
       COALESCE((SELECT SUM(t.amount) FROM transactions t
                 WHERE t.user_id = b.user_id AND t.category_id = b.category_id AND t.is_active = 1
                   AND t.date >= @from AND t.date < @to), 0) AS spent
FROM budgets b JOIN categories c ON c.id = b.category_id
WHERE b.user_id = @u AND b.[year] = @y AND b.[month] = @m
ORDER BY c.name COLLATE NOCASE",
                "@u", userId, "@y", year, "@m", month, "@from", from, "@to", from.AddMonths(1)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    list.Add(new BudgetRow
                    {
                        Id = r.GetInt32(0),
                        CategoryId = r.GetInt32(1),
                        CategoryName = r.GetString(2),
                        Amount = Dec(r, 3),
                        Spent = Dec(r, 4)
                    });
            return list;
        }

        /// <summary>Crea el presupuesto o, si la categoría ya tenía uno ese mes, actualiza su importe.</summary>
        public static void SaveBudget(int userId, int categoryId, int year, int month, decimal amount)
        {
            const string sql = @"
INSERT INTO budgets (user_id, category_id, [year], [month], amount) VALUES (@u, @c, @y, @m, @a)
ON CONFLICT (user_id, category_id, [year], [month])
DO UPDATE SET amount = excluded.amount, updated_at = CURRENT_TIMESTAMP";
            Validation.Amount(amount);
            Validation.Month(year, month);
            using (var cn = Open())
            {
                if (RequireCategory(cn, userId, categoryId) != "expense")
                    throw new UserException("Los presupuestos solo pueden ser de categorías de gasto.");
                using (var cmd = Cmd(cn, sql, "@a", amount, "@u", userId, "@c", categoryId, "@y", year, "@m", month))
                    cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteBudget(int userId, int id)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn, "DELETE FROM budgets WHERE id = @id AND user_id = @u", "@id", id, "@u", userId))
                cmd.ExecuteNonQuery();
        }

        /// <summary>Copia los presupuestos de un mes a otro sin pisar los que ya existan. Devuelve cuántos copió.</summary>
        public static int CopyBudgets(int userId, int fromYear, int fromMonth, int toYear, int toMonth)
        {
            const string sql = @"
INSERT INTO budgets (user_id, category_id, [year], [month], amount)
SELECT b.user_id, b.category_id, @ty, @tm, b.amount
FROM budgets b JOIN categories c ON c.id = b.category_id AND c.is_active = 1
WHERE b.user_id = @u AND b.[year] = @fy AND b.[month] = @fm
  AND NOT EXISTS (SELECT 1 FROM budgets x
                  WHERE x.user_id = b.user_id AND x.category_id = b.category_id AND x.[year] = @ty AND x.[month] = @tm)";
            using (var cn = Open())
            using (var cmd = Cmd(cn, sql, "@u", userId, "@fy", fromYear, "@fm", fromMonth, "@ty", toYear, "@tm", toMonth))
                return cmd.ExecuteNonQuery();
        }

        // ---------------------------------------------------------- Felicitaciones

        public static bool IsCelebrated(int userId, int year, int month)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "SELECT COUNT(*) FROM month_celebrations WHERE user_id = @u AND [year] = @y AND [month] = @m",
                "@u", userId, "@y", year, "@m", month))
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public static void MarkCelebrated(int userId, int year, int month)
        {
            using (var cn = Open())
            using (var cmd = Cmd(cn,
                "INSERT OR IGNORE INTO month_celebrations (user_id, [year], [month]) VALUES (@u, @y, @m)",
                "@u", userId, "@y", year, "@m", month))
                cmd.ExecuteNonQuery();
        }
    }
}
