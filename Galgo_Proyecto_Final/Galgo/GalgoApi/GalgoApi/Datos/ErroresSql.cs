using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GalgoApi.Datos
{
    // Identifica qué restricción de SQL Server rechazó un guardado (duplicados, llaves foráneas).
    public static class ErroresSql
    {
        // 2601 / 2627: fila duplicada en un índice único o en una restricción UNIQUE.
        public static bool EsDuplicado(DbUpdateException ex) =>
            ex.InnerException is SqlException { Number: 2601 or 2627 };

        // Duplicado en un índice o restricción concreta (el nombre aparece en el mensaje de SQL Server).
        public static bool EsDuplicado(DbUpdateException ex, string nombreRestriccion) =>
            EsDuplicado(ex) && ex.InnerException!.Message.Contains(nombreRestriccion, StringComparison.OrdinalIgnoreCase);

        // 547: llave foránea o restricción CHECK.
        public static bool EsRestriccion(DbUpdateException ex) =>
            ex.InnerException is SqlException { Number: 547 };
    }
}
