using SQLite;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CarWash.Database
{
    public class DatabaseHelper
    {
        private static string NameDatabase = Environment.ExpandEnvironmentVariables(ConfigurationManager.AppSettings["NameLDB"] ?? "CarWash.db");

        private static string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SplashCar"
        );

        private static string dbFile = Path.Combine(folder, NameDatabase);

        public static SQLiteConnection GetConnection()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dbFile));
            return new SQLiteConnection(dbFile);
        }

        public static bool Insert<T>(T item)
        {
            using (var conn = GetConnection())
            {
                conn.CreateTable<T>();
                return conn.Insert(item) > 0;
            }
        }

        public static bool Insert<T>(T item, out T objetoaux)
        {
            using (var conn = GetConnection())
            {
                conn.CreateTable<T>();
                int rows = conn.Insert(item);

                objetoaux = rows > 0 ? item : default(T);
                return rows > 0;
            }
        }

        public static bool Create<T>()
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.CreateTable<T>();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool CreateOrUpdateTable<T>()
        {
            try
            {
                using (var conn = GetConnection())
                {
                    var mapping = conn.GetMapping<T>();
                    string tableName = mapping.TableName;

                    conn.CreateTable<T>();

                    var existingColumns = conn.Query<ColumnInfo>(
                        $"PRAGMA table_info({tableName});");

                    var existingColumnNames = existingColumns
                        .Select(c => c.name)
                        .ToList();

                    foreach (var column in mapping.Columns)
                    {
                        if (!existingColumnNames.Contains(column.Name))
                        {
                            string sqlType = GetSQLiteType(column.ColumnType);

                            string alterQuery =
                                $"ALTER TABLE {tableName} ADD COLUMN {column.Name} {sqlType};";

                            conn.Execute(alterQuery);
                        }
                    }

                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void MigrarComisionesPorDia()
        {
            using (var conn = GetConnection())
            {
                conn.RunInTransaction(() =>
                {
                    var existingColumns = conn.Query<ColumnInfo>("PRAGMA table_info(OperarioComisiones);")
                        .Select(column => column.name)
                        .ToList();
                    if (existingColumns.Count == 0)
                        throw new InvalidOperationException("No existe la tabla OperarioComisiones para migrar.");

                    conn.Execute(@"
                        DELETE FROM OperarioComisiones
                        WHERE IdOperarioComision NOT IN (
                            SELECT MAX(IdOperarioComision)
                            FROM OperarioComisiones
                            GROUP BY idOperario, DiaSemana
                        );");

                    if (existingColumns.Contains("FechaInicio"))
                        conn.Execute("ALTER TABLE OperarioComisiones DROP COLUMN FechaInicio;");
                    if (existingColumns.Contains("FechaFin"))
                        conn.Execute("ALTER TABLE OperarioComisiones DROP COLUMN FechaFin;");

                    conn.Execute(@"
                        CREATE UNIQUE INDEX IF NOT EXISTS UX_OperarioComisiones_Operario_DiaSemana
                        ON OperarioComisiones (idOperario, DiaSemana);");
                });
            }
        }

        public static void InicializarConfiguracionNomina()
        {
            using (var conn = GetConnection())
            {
                conn.Execute(@"
                    CREATE TABLE IF NOT EXISTS ConfiguracionNomina (
                        Id INTEGER NOT NULL PRIMARY KEY CHECK (Id = 1),
                        AplicarAjusteInasistencia INTEGER NOT NULL DEFAULT 1,
                        PorcentajeInasistenciaNoAutorizada TEXT NOT NULL DEFAULT '35'
                    );");
                var existingColumns = conn.Query<ColumnInfo>("PRAGMA table_info(ConfiguracionNomina);")
                    .Select(column => column.name)
                    .ToList();
                if (!existingColumns.Contains("AplicarAjusteInasistencia"))
                    conn.Execute("ALTER TABLE ConfiguracionNomina ADD COLUMN AplicarAjusteInasistencia INTEGER NOT NULL DEFAULT 1;");
                conn.Execute(@"
                    INSERT OR IGNORE INTO ConfiguracionNomina
                        (Id, AplicarAjusteInasistencia, PorcentajeInasistenciaNoAutorizada)
                    VALUES (1, 1, '35');");
            }
        }

        public static bool ObtenerAplicarAjusteInasistencia()
        {
            using (var conn = GetConnection())
                return conn.ExecuteScalar<int>(
                    "SELECT AplicarAjusteInasistencia FROM ConfiguracionNomina WHERE Id = 1;") != 0;
        }

        public static decimal ObtenerPorcentajeInasistenciaNoAutorizada()
        {
            using (var conn = GetConnection())
            {
                var valor = conn.ExecuteScalar<string>(
                    "SELECT PorcentajeInasistenciaNoAutorizada FROM ConfiguracionNomina WHERE Id = 1;");
                if (!decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var porcentaje)
                    || porcentaje <= 0 || porcentaje > 100)
                    throw new InvalidOperationException("El porcentaje de comisión por inasistencia configurado no es válido.");
                return porcentaje;
            }
        }

        public static void GuardarConfiguracionNomina(bool aplicarAjusteInasistencia, decimal porcentaje)
        {
            if (porcentaje <= 0 || porcentaje > 100)
                throw new ArgumentOutOfRangeException(nameof(porcentaje), "El porcentaje debe ser mayor que 0 y menor o igual que 100.");

            using (var conn = GetConnection())
            {
                var actualizados = conn.Execute(
                    @"UPDATE ConfiguracionNomina
                      SET AplicarAjusteInasistencia = ?, PorcentajeInasistenciaNoAutorizada = ?
                      WHERE Id = 1;",
                    aplicarAjusteInasistencia ? 1 : 0,
                    porcentaje.ToString(CultureInfo.InvariantCulture));
                if (actualizados != 1)
                    throw new InvalidOperationException("No se pudo guardar la configuración de nómina.");
            }
        }

        public static int MigrarFechasFestivosIso()
        {
            try
            {
                using (var conn = GetConnection())
                {
                    var legacyRows = conn.Query<FestivoFechaTexto>(
                        @"SELECT IdFestivo, CAST(Fecha AS TEXT) AS FechaTexto
                          FROM Festivos
                          WHERE typeof(Fecha) = 'text';");
                    var rowsToConvert = new List<FestivoFechaNormalizada>();

                    foreach (var row in legacyRows)
                    {
                        if (!DateTime.TryParseExact(row.FechaTexto, "yyyy-MM-dd",
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
                            throw new InvalidOperationException(
                                $"La fecha almacenada del festivo {row.IdFestivo} ('{row.FechaTexto}') "
                                + "no tiene el formato ISO yyyy-MM-dd; no se modificó ningún registro.");

                        rowsToConvert.Add(new FestivoFechaNormalizada
                        {
                            IdFestivo = row.IdFestivo,
                            Ticks = fecha.Ticks
                        });
                    }

                    if (rowsToConvert.Count == 0)
                        return 0;

                    conn.RunInTransaction(() =>
                    {
                        foreach (var row in rowsToConvert)
                        {
                            var updated = conn.Execute(
                                @"UPDATE Festivos
                                  SET Fecha = ?
                                  WHERE IdFestivo = ? AND typeof(Fecha) = 'text';",
                                row.Ticks, row.IdFestivo);
                            if (updated != 1)
                                throw new InvalidOperationException(
                                    $"No se pudo normalizar la fecha del festivo {row.IdFestivo}.");
                        }
                    });
                    return rowsToConvert.Count;
                }
            }
            catch (SQLiteException error)
            {
                throw new InvalidOperationException(
                    "No se pudieron normalizar las fechas almacenadas de los festivos.", error);
            }
        }

        public static bool Drop<T>()
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.DropTable<T>();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool Update<T>(T item)
        {
            using (var conn = GetConnection())
            {
                conn.CreateTable<T>();
                return conn.Update(item) > 0;
            }
        }

        public static bool Delete<T>(T item)
        {
            using (var conn = GetConnection())
            {
                conn.CreateTable<T>();
                return conn.Delete(item) > 0;
            }
        }

        public static List<T> Read<T>() where T : new()
        {
            using (var conn = GetConnection())
            {
                conn.CreateTable<T>();
                return conn.Table<T>().ToList();
            }
        }

        public static List<T> Read<T>(T item) where T : new()
        {
            using (var conn = GetConnection())
            {
                conn.CreateTable<T>();
                return conn.Table<T>().ToList();
            }
        }

        public static List<T> ReadList<T>() where T : new()
        {
            using (var conn = GetConnection())
            {
                conn.CreateTable<T>();
                return conn.Table<T>().ToList();
            }
        }

        private static string GetSQLiteType(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;

            if (type == typeof(int)) return "INTEGER";
            if (type == typeof(long)) return "INTEGER";
            if (type == typeof(bool)) return "INTEGER";
            if (type == typeof(string)) return "TEXT";
            if (type == typeof(double)) return "REAL";
            if (type == typeof(float)) return "REAL";
            if (type == typeof(DateTime)) return "TEXT";

            return "TEXT";
        }

        private sealed class FestivoFechaTexto
        {
            public int IdFestivo { get; set; }
            public string FechaTexto { get; set; } = "";

            public FestivoFechaTexto() { }
        }

        private sealed class FestivoFechaNormalizada
        {
            public int IdFestivo { get; set; }
            public long Ticks { get; set; }
        }
    }
}