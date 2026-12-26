using System;
using System.Data.SQLite;
using System.IO;
using System.Reflection;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.Data
{
    /// <summary>
    /// Base de datos SQLite portable: un único archivo (datos\gestor.db) junto al ejecutable.
    /// Para llevarte la app y tus datos a otro equipo basta con copiar la carpeta entera.
    /// </summary>
    internal static class Db
    {
        public static string ConnectionString { get; private set; }
        public static string DatabasePath { get; private set; }

        /// <param name="dataDirectory">Carpeta de los datos; por defecto, "datos" junto al ejecutable.</param>
        public static void Initialize(string dataDirectory = null)
        {
            string dir = dataDirectory ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "datos");
            try
            {
                Directory.CreateDirectory(dir);
            }
            catch (Exception ex)
            {
                throw new UserException(
                    "No se puede escribir en la carpeta de la aplicación.\n" +
                    "Si abriste el programa desde dentro del .zip, extráelo primero a una carpeta normal.", ex);
            }

            DatabasePath = Path.Combine(dir, "gestor.db");
            bool isNewDatabase = !File.Exists(DatabasePath);
            ConnectionString = BuildConnectionString(DatabasePath);
            Prepare(DatabasePath, isNewDatabase);
        }

        internal static string BuildConnectionString(string path)
        {
            return new SQLiteConnectionStringBuilder
            {
                DataSource = path,
                ForeignKeys = true,
                Pooling = false,           // evita que el archivo quede bloqueado al copiarlo
                JournalMode = SQLiteJournalModeEnum.Delete
            }.ToString();
        }

        /// <summary>Crea lo que falte y actualiza el archivo a la versión que espera la aplicación.</summary>
        /// <param name="skipBackup">Para archivos nuevos o duplicados, que no necesitan copia previa.</param>
        internal static void Prepare(string path, bool skipBackup)
        {
            string connectionString = BuildConnectionString(path);
            ApplySchema(connectionString);
            Migrations.Run(connectionString, path, skipBackup);
        }

        private static void ApplySchema(string connectionString)
        {
            string script;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("schema.sql"))
            {
                if (s == null) throw new InvalidOperationException("Falta el recurso schema.sql.");
                using (var reader = new StreamReader(s)) script = reader.ReadToEnd();
            }

            using (var cn = new SQLiteConnection(connectionString))
            {
                cn.Open();
                using (var cmd = new SQLiteCommand(script, cn)) cmd.ExecuteNonQuery();
            }
        }
    }
}
