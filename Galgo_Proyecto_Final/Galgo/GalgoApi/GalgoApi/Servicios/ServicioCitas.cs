using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    public class ServicioCitas : IServicioCitas
    {
        private const string MENSAJE_HORA_TOMADA = "Esa hora ya fue tomada. Elige otra.";

        private readonly ContextoGalgo _contexto;

        public ServicioCitas(ContextoGalgo contexto)
        {
            _contexto = contexto;
        }

        public async Task<IReadOnlyList<string>> ObtenerHorasDisponiblesAsync(DateOnly fecha)
        {
            // No se puede pedir cita en el pasado ni más allá del límite de anticipación.
            var ahora = Cita.AhoraEnTaller();
            var hoy = DateOnly.FromDateTime(ahora);
            if (fecha < hoy || fecha > hoy.AddDays(Cita.DIAS_MAXIMOS_ANTICIPACION))
            {
                return Array.Empty<string>();
            }

            var ocupadas = await _contexto.Citas
                .AsNoTracking()
                .Where(c => c.Fecha == fecha && c.Estado != Cita.ESTADO_CANCELADA)
                .Select(c => c.Hora)
                .ToListAsync();

            // Hoy solo se ofrecen las horas que todavía no han pasado.
            var horaActual = TimeOnly.FromDateTime(ahora);

            return Cita.HorasDelDia(fecha)
                .Where(hora => !ocupadas.Contains(hora))
                .Where(hora => fecha > hoy || hora > horaActual)
                .Select(hora => hora.ToString("HH:mm"))
                .ToList();
        }

        public async Task<IReadOnlyList<CitaDto>> ObtenerTodasAsync(string? estado)
        {
            if (!string.IsNullOrWhiteSpace(estado) && !Cita.EsEstadoValido(estado))
            {
                throw new ExcepcionSolicitudInvalida($"El estado '{estado}' no es válido.");
            }

            var consulta = ConsultaConDatos();
            if (!string.IsNullOrWhiteSpace(estado))
            {
                consulta = consulta.Where(c => c.Estado == estado);
            }

            var citas = await consulta
                .OrderBy(c => c.Fecha)
                .ThenBy(c => c.Hora)
                .ToListAsync();

            return citas.Select(ConvertirADto).ToList();
        }

        public async Task<IReadOnlyList<CitaDto>> ObtenerMiasAsync(int clienteId)
        {
            // Solo las citas de los vehículos del cliente del token: nadie ve citas ajenas.
            var citas = await ConsultaConDatos()
                .Where(c => c.Vehiculo.ClienteId == clienteId)
                .OrderByDescending(c => c.Fecha)
                .ThenByDescending(c => c.Hora)
                .ToListAsync();

            return citas.Select(ConvertirADto).ToList();
        }

        public async Task<CitaDto?> ObtenerPorIdAsync(int id, int usuarioId, bool esPersonal)
        {
            var consulta = ConsultaConDatos().Where(c => c.Id == id);

            // Un cliente solo puede ver sus propias citas; si es de otro, responde como si no existiera.
            if (!esPersonal)
            {
                consulta = consulta.Where(c => c.Vehiculo.ClienteId == usuarioId);
            }

            var cita = await consulta.FirstOrDefaultAsync();
            return cita is null ? null : ConvertirADto(cita);
        }

        public async Task<CitaDto> SolicitarAsync(int clienteId, SolicitarCitaDto dto)
        {
            var fecha = dto.Fecha!.Value;   // [Required] garantiza que no es null
            var hora = TimeOnly.ParseExact(dto.Hora, "HH:mm");   // El patrón del DTO garantiza el formato
            string placa = Vehiculo.NormalizarPlaca(dto.Placa);

            // Todas las reglas se comprueban antes de tocar nada.
            await ValidarReglasDeNegocioAsync(clienteId, fecha, hora);
            var servicios = ValidarServicios(dto.Tipo, dto.Servicios);
            var vehiculo = await ObtenerVehiculoDelClienteAsync(clienteId, placa);

            // El vehículo se registra la primera vez; si ya existe, se actualizan marca y color.
            if (vehiculo is null)
            {
                vehiculo = new Vehiculo { ClienteId = clienteId, Placa = placa };
                _contexto.Vehiculos.Add(vehiculo);
            }
            vehiculo.Marca = dto.Marca.Trim();
            vehiculo.Color = dto.Color.Trim();

            var cita = new Cita
            {
                Vehiculo = vehiculo,
                Tipo = dto.Tipo,
                Fecha = fecha,
                Hora = hora,
                Descripcion = dto.Descripcion.Trim(),
                Estado = Cita.ESTADO_PENDIENTE,   // Toda cita nueva espera la aprobación del encargado
                Nota = string.Empty
            };

            foreach (string servicio in servicios)
            {
                cita.CitaServicios.Add(new CitaServicio { Servicio = servicio });
            }

            _contexto.Citas.Add(cita);
            await GuardarCambiosAsync();   // Aquí SQL Server asigna los Id y el código GAL-0001

            // Se vuelve a consultar para incluir al cliente y el código en la respuesta.
            return ConvertirADto(await ConsultaConDatos().FirstAsync(c => c.Id == cita.Id));
        }

        public async Task<bool> CambiarEstadoAsync(int id, CambiarEstadoDto dto)
        {
            if (!Cita.EsEstadoValido(dto.Estado))
            {
                throw new ExcepcionSolicitudInvalida($"El estado '{dto.Estado}' no es válido.");
            }

            var cita = await _contexto.Citas
                .Include(c => c.Factura)
                .Include(c => c.Abonos)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cita is null)
            {
                return false;
            }

            // 409: solo se permiten ciertos cambios de estado (por ejemplo, una cita Pendiente no puede pasar a Completada).
            if (!Cita.EsTransicionValida(cita.Estado, dto.Estado))
            {
                throw new ExcepcionConflicto($"No se puede pasar una cita de '{cita.Estado}' a '{dto.Estado}'.");
            }

            // 409: cancelar no es posible si ya se facturó o si el cliente ya pagó un abono (primero hay que anularlo).
            if (dto.Estado == Cita.ESTADO_CANCELADA && cita.Estado != Cita.ESTADO_CANCELADA)
            {
                if (cita.Factura is not null)
                {
                    throw new ExcepcionConflicto($"No se puede cancelar la cita {cita.Codigo}: ya tiene la factura {cita.Factura.Numero}.");
                }

                if (cita.Abonos.Any(a => a.Estado == Abono.ESTADO_RECIBIDO))
                {
                    throw new ExcepcionConflicto($"No se puede cancelar la cita {cita.Codigo}: tiene abonos recibidos. Anúlelos (devolución) primero.");
                }

                // Los abonos que solo estaban solicitados dejan de tener sentido.
                foreach (var abono in cita.Abonos.Where(a => a.Estado == Abono.ESTADO_SOLICITADO))
                {
                    abono.Estado = Abono.ESTADO_ANULADO;
                }
            }

            // Reactivar una cita cancelada solo es posible si nadie más tomó su fecha y hora mientras tanto.
            if (cita.Estado == Cita.ESTADO_CANCELADA && dto.Estado != Cita.ESTADO_CANCELADA)
            {
                bool horaTomada = await _contexto.Citas.AnyAsync(c =>
                    c.Id != id && c.Fecha == cita.Fecha && c.Hora == cita.Hora && c.Estado != Cita.ESTADO_CANCELADA);

                if (horaTomada)
                {
                    throw new ExcepcionConflicto("No se puede reactivar la cita: otra cita ya ocupa esa fecha y hora.");
                }
            }

            cita.CambiarEstado(dto.Estado, dto.Nota);
            await GuardarCambiosAsync();   // EF detecta qué cambió y genera el UPDATE
            return true;
        }

        // ───────── Métodos privados de apoyo ─────────

        private IQueryable<Cita> ConsultaConDatos()
        {
            return _contexto.Citas
                .AsNoTracking()
                .Include(c => c.Vehiculo).ThenInclude(v => v.Cliente)
                .Include(c => c.CitaServicios)
                .Include(c => c.Factura)
                .Include(c => c.Abonos);
        }

        // Reglas que las anotaciones del DTO no pueden comprobar porque necesitan el calendario o la base de datos.
        private async Task ValidarReglasDeNegocioAsync(int clienteId, DateOnly fecha, TimeOnly hora)
        {
            // 400: la cuenta del token ya no existe (por ejemplo, el administrador la eliminó).
            bool clienteExiste = await _contexto.Usuarios.AnyAsync(u => u.Id == clienteId && u.Rol == Usuario.ROL_CLIENTE);
            if (!clienteExiste)
            {
                throw new ExcepcionSolicitudInvalida("Su cuenta ya no existe. Cierre la sesión y vuelva a registrarse.");
            }

            var ahora = Cita.AhoraEnTaller();
            var hoy = DateOnly.FromDateTime(ahora);

            if (fecha < hoy)
            {
                throw new ExcepcionSolicitudInvalida("La fecha no puede ser anterior a hoy.");
            }

            if (fecha > hoy.AddDays(Cita.DIAS_MAXIMOS_ANTICIPACION))
            {
                throw new ExcepcionSolicitudInvalida($"Solo se pueden pedir citas con hasta {Cita.DIAS_MAXIMOS_ANTICIPACION} días de anticipación.");
            }

            var horasDelDia = Cita.HorasDelDia(fecha);
            if (horasDelDia.Count == 0)
            {
                throw new ExcepcionSolicitudInvalida("El taller no atiende los domingos.");
            }

            if (!horasDelDia.Contains(hora))
            {
                throw new ExcepcionSolicitudInvalida("La hora elegida está fuera del horario de atención de ese día.");
            }

            if (fecha == hoy && hora <= TimeOnly.FromDateTime(ahora))
            {
                throw new ExcepcionSolicitudInvalida("Esa hora ya pasó. Elija una hora posterior a la actual.");
            }

            // 409: una sola cita activa por fecha y hora.
            bool horaTomada = await _contexto.Citas.AnyAsync(c =>
                c.Fecha == fecha && c.Hora == hora && c.Estado != Cita.ESTADO_CANCELADA);
            if (horaTomada)
            {
                throw new ExcepcionConflicto(MENSAJE_HORA_TOMADA);
            }
        }

        // 400: cada servicio debe existir en el catálogo del tipo de cita. Devuelve la lista limpia.
        private static List<string> ValidarServicios(string tipo, IEnumerable<string> elegidos)
        {
            if (!Cita.SERVICIOS_POR_TIPO.TryGetValue(tipo, out var catalogo))
            {
                throw new ExcepcionSolicitudInvalida("El tipo de cita no es válido.");
            }

            var servicios = new List<string>();

            foreach (string nombre in elegidos.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()))
            {
                string? oficial = catalogo.FirstOrDefault(c => string.Equals(c, nombre, StringComparison.OrdinalIgnoreCase));
                if (oficial is null)
                {
                    throw new ExcepcionSolicitudInvalida($"El servicio '{nombre}' no corresponde al tipo de cita elegido.");
                }

                if (!servicios.Contains(oficial))
                {
                    servicios.Add(oficial);
                }
            }

            return servicios;
        }

        // 409: una placa pertenece a un solo cliente. Devuelve el vehículo o null si es nuevo.
        private async Task<Vehiculo?> ObtenerVehiculoDelClienteAsync(int clienteId, string placa)
        {
            var vehiculo = await _contexto.Vehiculos.FirstOrDefaultAsync(v => v.Placa == placa);

            if (vehiculo is not null && vehiculo.ClienteId != clienteId)
            {
                throw new ExcepcionConflicto(
                    $"La placa {placa} ya está registrada a nombre de otro cliente. Si el vehículo cambió de dueño, comuníquese con el taller.");
            }

            return vehiculo;
        }

        // Guarda los cambios y convierte los errores de SQL Server en errores del negocio.
        private async Task GuardarCambiosAsync()
        {
            try
            {
                await _contexto.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresSql.EsDuplicado(ex, "UQ_Vehiculos_Placa"))
            {
                throw new ExcepcionConflicto("Esa placa se acaba de registrar en otra solicitud. Intente de nuevo.");
            }
            catch (DbUpdateException ex) when (ErroresSql.EsDuplicado(ex, "UQ_CitaServicios"))
            {
                throw new ExcepcionConflicto("Hay servicios repetidos en la solicitud.");
            }
            catch (DbUpdateException ex) when (ErroresSql.EsDuplicado(ex))
            {
                // UX_Citas_FechaHora_Activas: otra solicitud tomó la misma fecha y hora.
                throw new ExcepcionConflicto(MENSAJE_HORA_TOMADA);
            }
            catch (DbUpdateException ex) when (ErroresSql.EsRestriccion(ex))
            {
                // 547: violación de una llave foránea (el cliente fue eliminado mientras tanto) o de un CHECK.
                throw new ExcepcionSolicitudInvalida("No se pudo guardar la cita: revise los datos o vuelva a iniciar sesión.");
            }
        }

        private static CitaDto ConvertirADto(Cita cita)
        {
            var cliente = cita.Vehiculo.Cliente;

            return new CitaDto(
                cita.Id,
                cita.Codigo,
                new ClienteResumenDto(cliente.Id, cliente.Nombre, cliente.Apellido, cliente.Correo, cliente.Telefono),
                cita.Vehiculo.Marca,
                cita.Vehiculo.Placa,
                cita.Vehiculo.Color,
                cita.Tipo,
                cita.CitaServicios.OrderBy(s => s.Id).Select(s => s.Servicio).ToList(),
                cita.Fecha,
                cita.Hora.ToString("HH:mm"),
                cita.Descripcion,
                cita.Estado,
                cita.Nota,
                cita.Factura is null ? null : new FacturaResumenDto(cita.Factura.Id, cita.Factura.Numero),
                cita.Abonos.OrderBy(a => a.Id).Select(ServicioAbonos.ConvertirADto).ToList());
        }
    }
}
