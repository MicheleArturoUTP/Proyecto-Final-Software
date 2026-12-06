namespace GalgoApi.Modelos
{
    public partial class Cita
    {
        // Estados por los que pasa una cita.
        public const string ESTADO_PENDIENTE = "Pendiente";
        public const string ESTADO_CONFIRMADA = "Confirmada";
        public const string ESTADO_EN_REVISION = "En revisión";
        public const string ESTADO_EN_REPARACION = "En reparación";
        public const string ESTADO_ESPERANDO_REFACCION = "Esperando refacción";
        public const string ESTADO_COMPLETADA = "Completada";
        public const string ESTADO_CANCELADA = "Cancelada";

        // Tipos de cita: la clave interna es lo que se guarda en la base de datos.
        public const string TIPO_REVISION = "revision";
        public const string TIPO_REPARACION = "reparacion";
        public const string TIPO_ADICIONALES = "adicionales";

        public const string NOTA_ESPERANDO_REFACCION = "En espera de refacción.";

        // Servicios que se pueden elegir según el tipo de cita.
        public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> SERVICIOS_POR_TIPO =
            new Dictionary<string, IReadOnlyList<string>>
            {
                [TIPO_REVISION] = new[]
                {
                    "Diagnóstico computarizado", "Inspección de la computadora (ECU)", "Revisión de motor de arranque",
                    "Revisión de bomba de combustible", "Revisión del sistema de inyección"
                },
                [TIPO_REPARACION] = new[]
                {
                    "Reparación de motor", "Reparación de transmisión", "Cambio de correa de tiempo",
                    "Cambio de disco y pastillas de frenos", "Cambio de balineras", "Cambio de platos",
                    "Cambio de sensores", "Servicio eléctrico y electrónico"
                },
                [TIPO_ADICIONALES] = new[]
                {
                    "Mantenimiento preventivo", "Cambio de aceite de motor", "Cambio de aceite de transmisión",
                    "Cambio de líquido de frenos", "Cambio de filtro de motor", "Cambio de filtro de aceite",
                    "Cambio de filtro de aire acondicionado", "Alineación y balanceo", "Limpieza de inyectores"
                }
            };

        // Con cuántos días de anticipación se puede pedir una cita.
        public const int DIAS_MAXIMOS_ANTICIPACION = 90;

        // Hora actual en Panamá (UTC-5), sin importar la zona horaria del servidor.
        public static DateTime AhoraEnTaller()
        {
            return DateTime.UtcNow.AddHours(-5);
        }

        public static readonly IReadOnlyList<string> ESTADOS = new[]
        {
            ESTADO_PENDIENTE, ESTADO_CONFIRMADA, ESTADO_EN_REVISION, ESTADO_EN_REPARACION,
            ESTADO_ESPERANDO_REFACCION, ESTADO_COMPLETADA, ESTADO_CANCELADA
        };

        public static bool EsEstadoValido(string? estado)
        {
            return estado is not null && ESTADOS.Contains(estado);
        }

        // Cambios de estado permitidos (una cita aprobada nunca vuelve a Pendiente).
        public static bool EsTransicionValida(string desde, string hasta)
        {
            if (desde == hasta)
            {
                return true;
            }

            return desde switch
            {
                ESTADO_PENDIENTE => hasta is ESTADO_CONFIRMADA or ESTADO_CANCELADA,
                ESTADO_CANCELADA => hasta is ESTADO_PENDIENTE or ESTADO_CONFIRMADA,
                _ => hasta != ESTADO_PENDIENTE
            };
        }

        // Horario del taller: lunes a viernes 8:00-16:00, sábado 8:00-11:00. Citas de una hora, en punto.
        public static IReadOnlyList<TimeOnly> HorasDelDia(DateOnly fecha)
        {
            int ultimaHora = fecha.DayOfWeek switch
            {
                DayOfWeek.Sunday => -1,
                DayOfWeek.Saturday => 11,
                _ => 16
            };

            var horas = new List<TimeOnly>();
            for (int hora = 8; hora <= ultimaHora; hora++)
            {
                horas.Add(new TimeOnly(hora, 0));
            }
            return horas;
        }

        // Suma de los abonos que el cliente ya pagó (solo los Recibidos). Se descuenta del total de la factura.
        public decimal TotalAbonado
        {
            get { return Abonos.Where(a => a.Estado == Abono.ESTADO_RECIBIDO).Sum(a => a.Monto); }
        }

        // Solo se factura una cita ya aprobada y que no esté cancelada.
        public bool PuedeFacturarse
        {
            get { return Estado != ESTADO_PENDIENTE && Estado != ESTADO_CANCELADA; }
        }

        // Cambia el estado y la nota (si nota es null se conserva la actual).
        public void CambiarEstado(string estado, string? nota)
        {
            Estado = estado;

            if (nota is not null)
            {
                Nota = nota.Trim();
            }

            if (estado == ESTADO_ESPERANDO_REFACCION && string.IsNullOrWhiteSpace(Nota))
            {
                Nota = NOTA_ESPERANDO_REFACCION;
            }
        }
    }
}
