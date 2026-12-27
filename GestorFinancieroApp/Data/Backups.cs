using System;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.Data
{
    /// <summary>
    /// Copias de seguridad hechas a mano. Una copia es un archivo .db con los datos de todas las cuentas.
    /// Al recuperar, la copia elegida solo se lee: se comprueba y se actualiza un duplicado, y antes de
    /// sustituir los datos actuales estos se guardan en datos\copias.
    /// </summary>
    internal static class Backups
    {
        private static readonly string[] RequiredTables =
            { "users", "categories", "transactions", "budgets", "month_celebrations", "income_prompt_skips" };

        public static string SuggestedFileName(DateTime now)
        {
            return "GestorFinanciero-copia-" + now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".db";
        }

        /// <summary>Guarda una copia completa y comprobada en la ruta indicada.</summary>
        public static void Create(string target)
        {
            target = Path.GetFullPath(target);
            if (IsLiveDatabase(target))
                throw new UserException("Ese es el archivo que usa la aplicación. Elige otra carpeta u otro nombre.");

            // Primero en un archivo temporal: si algo falla, no se estropea una copia anterior con el mismo nombre.
            string temp = target + ".tmp";
            try
            {
                File.Delete(temp);
                using (var source = new SQLiteConnection(Db.ConnectionString))
                using (var copy = new SQLiteConnection(Db.BuildConnectionString(temp)))
                {
                    source.Open();
                    copy.Open();
                    source.BackupDatabase(copy, "main", "main", -1, null, 0);
                }
                Check(temp);
                Swap(temp, target);
            }
            finally
            {
                TryDelete(temp);
            }
            AppLog.Info("Copia de seguridad creada");
        }

        /// <summary>Sustituye los datos actuales por los de la copia.</summary>
        /// <returns>La ruta donde se han guardado los datos que había, o null si no había.</returns>
        public static string Restore(string source)
        {
            source = Path.GetFullPath(source);
            if (IsLiveDatabase(source))
                throw new UserException("Ese es el archivo que ya usa la aplicación. Elige una copia de seguridad.");
            if (!File.Exists(source))
                throw new UserException("No se encuentra ese archivo.");

            string live = Db.DatabasePath;
            string incoming = live + ".entrante";
            try
            {
                File.Copy(source, incoming, true);
                File.SetAttributes(incoming, FileAttributes.Normal);
                Check(incoming);
                Db.Prepare(incoming, true); // La deja lista para esta versión antes de tocar los datos actuales.
                CheckRecoveryColumns(incoming);
                string saved = SaveCurrent(live);
                Swap(incoming, live);
                AppLog.Info("Copia de seguridad recuperada");
                return saved;
            }
            finally
            {
                TryDelete(incoming);
                TryDelete(incoming + "-journal");
            }
        }

        private static bool IsLiveDatabase(string path)
        {
            return string.Equals(path, Path.GetFullPath(Db.DatabasePath), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Comprueba que el archivo es una base de datos sana de esta aplicación.</summary>
        private static void Check(string path)
        {
            try
            {
                using (var cn = new SQLiteConnection(Db.BuildConnectionString(path)))
                {
                    cn.Open();
                    if (!string.Equals(Scalar(cn, "PRAGMA integrity_check(1)") as string, "ok", StringComparison.OrdinalIgnoreCase))
                        throw new UserException("Esa copia está dañada y no se puede usar. No se ha cambiado nada.");

                    foreach (string table in RequiredTables)
                        if (Count(cn, "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '" + table + "'") == 0)
                            throw NotABackup(null);

                    // La aplicación no crea disparadores ni vistas: si los hay, alguien ha manipulado el archivo.
                    if (Count(cn, "SELECT COUNT(*) FROM sqlite_master WHERE type IN ('trigger', 'view')") > 0)
                        throw NotABackup(null);

                    if (Count(cn, "SELECT COUNT(*) FROM users") == 0)
                        throw new UserException("Esa copia no tiene ninguna cuenta. No se ha cambiado nada.");
                }
                // Lanza el aviso adecuado si la copia es de una versión más nueva.
                Migrations.RequireSupported(Migrations.ReadVersion(Db.BuildConnectionString(path)));
            }
            catch (SQLiteException ex)
            {
                throw NotABackup(ex);
            }
        }

        /// <summary>
        /// Rechaza una copia que dice ser de esta versión pero a la que le falta lo que añadió la migración 2:
        /// no se volvería a crear y el código de recuperación fallaría siempre.
        /// </summary>
        private static void CheckRecoveryColumns(string path)
        {
            using (var cn = new SQLiteConnection(Db.BuildConnectionString(path)))
            {
                cn.Open();
                if (Count(cn, "SELECT COUNT(*) FROM pragma_table_info('users') WHERE name IN ('recovery_id', 'recovery_hash')") != 2 ||
                    Count(cn, "SELECT COUNT(*) FROM pragma_index_list('users') i WHERE i.name = 'ux_users_recovery_id' AND i.\"unique\" = 1 " +
                              "AND i.partial = 0 AND (SELECT group_concat(COALESCE(name, '?')) FROM pragma_index_info(i.name)) = 'recovery_id'") == 0)
                    throw NotABackup(null);
            }
        }

        private static UserException NotABackup(Exception inner)
        {
            return new UserException("Ese archivo no es una copia de seguridad de Gestor Financiero. No se ha cambiado nada.", inner);
        }

        private static string SaveCurrent(string live)
        {
            if (!File.Exists(live)) return null;
            string dir = Path.Combine(Path.GetDirectoryName(live), "copias");
            Directory.CreateDirectory(dir);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
            string target = Path.Combine(dir, "antes-de-recuperar-" + stamp + ".db");
            File.Copy(live, target, false);
            // Si quedó una operación a medias, su diario va con los datos a los que pertenece.
            if (File.Exists(live + "-journal")) File.Copy(live + "-journal", target + "-journal", false);
            return target;
        }

        /// <summary>Pone un archivo en el lugar de otro. Si algo falla, deja el que había.</summary>
        private static void Swap(string incoming, string target)
        {
            // El diario va siempre con su base de datos: el de los datos anteriores dañaría los nuevos.
            string[] parts = { "", "-journal" };
            const string aside = ".anterior";
            foreach (string part in parts) File.Delete(target + part + aside);
            try
            {
                foreach (string part in parts)
                    if (File.Exists(target + part)) File.Move(target + part, target + part + aside);
                File.Move(incoming, target);
            }
            catch
            {
                foreach (string part in parts)
                    if (File.Exists(target + part + aside) && !File.Exists(target + part))
                        File.Move(target + part + aside, target + part);
                throw;
            }
            foreach (string part in parts) TryDelete(target + part + aside);
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static object Scalar(SQLiteConnection cn, string sql)
        {
            using (var cmd = new SQLiteCommand(sql, cn)) return cmd.ExecuteScalar();
        }

        private static long Count(SQLiteConnection cn, string sql)
        {
            return Convert.ToInt64(Scalar(cn, sql), CultureInfo.InvariantCulture);
        }
    }
}
