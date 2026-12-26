using System;
using System.Data.SQLite;
using System.IO;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.Data
{
    /// <summary>Convierte un error en una explicación sencilla: qué pasa y qué puede hacer el usuario.</summary>
    internal static class ErrorMessages
    {
        public static string For(Exception ex)
        {
            var user = ex as UserException;
            if (user != null) return user.Message;

            var sqlite = ex as SQLiteException;
            if (sqlite != null) return ForSqlite(Primary(sqlite));

            if (ex is UnauthorizedAccessException)
                return "Windows no deja escribir en esa carpeta. Elige otra o comprueba sus permisos.";
            if (ex is IOException)
                return "No se pudo leer o escribir el archivo. Comprueba que hay espacio, que la unidad sigue conectada " +
                       "y que ningún otro programa lo está usando.";
            return "Ha ocurrido un error inesperado. Comprueba si el último cambio se ha guardado antes de repetirlo.";
        }

        /// <summary>Indica si el error se debe a que el archivo de datos está dañado o no es una base de datos.</summary>
        public static bool IsDamagedFile(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                var sqlite = e as SQLiteException;
                if (sqlite == null) continue;
                SQLiteErrorCode code = Primary(sqlite);
                return code == SQLiteErrorCode.Corrupt || code == SQLiteErrorCode.NotADb;
            }
            return false;
        }

        // SQLite añade detalles en los bits altos (por ejemplo IoErr_Read): aquí basta el código principal.
        private static SQLiteErrorCode Primary(SQLiteException ex)
        {
            return (SQLiteErrorCode)((int)ex.ResultCode & 0xFF);
        }

        private static string ForSqlite(SQLiteErrorCode code)
        {
            switch (code)
            {
                case SQLiteErrorCode.Busy:
                case SQLiteErrorCode.Locked:
                    return "Otro programa está usando los datos. Cierra otras ventanas de Gestor Financiero e inténtalo de nuevo.";
                case SQLiteErrorCode.Full:
                    return "No queda espacio en el disco. Libera espacio e inténtalo de nuevo.";
                case SQLiteErrorCode.ReadOnly:
                case SQLiteErrorCode.CantOpen:
                case SQLiteErrorCode.Perm:
                    return "No se puede escribir en la carpeta de los datos. Comprueba que no es de solo lectura.";
                case SQLiteErrorCode.Corrupt:
                case SQLiteErrorCode.NotADb:
                    return "El archivo de datos está dañado. Puedes recuperar una copia de seguridad.";
                case SQLiteErrorCode.Constraint:
                    return "Los datos no se han guardado porque alguno no es válido.";
                default:
                    return "No se pudo acceder a los datos. Inténtalo de nuevo; si se repite, cierra y abre la aplicación.";
            }
        }
    }
}
