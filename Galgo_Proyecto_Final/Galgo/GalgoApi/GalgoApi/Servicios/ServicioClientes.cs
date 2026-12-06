using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.DTOs;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    // Gestión de clientes por parte del personal autorizado. Solo trabaja con usuarios de rol cliente.
    public class ServicioClientes : IServicioClientes
    {
        private readonly ContextoGalgo _contexto;

        public ServicioClientes(ContextoGalgo contexto)
        {
            _contexto = contexto;
        }

        public async Task<IReadOnlyList<ClienteDto>> ObtenerTodosAsync()
        {
            // El conteo de citas (a través de sus vehículos) se traduce a un COUNT en SQL: no se cargan en memoria.
            return await _contexto.Usuarios
                .AsNoTracking()
                .Where(u => u.Rol == Usuario.ROL_CLIENTE)
                .OrderBy(u => u.Apellido)
                .ThenBy(u => u.Nombre)
                .Select(u => new ClienteDto(u.Id, u.Rol, u.Nombre, u.Apellido, u.Correo, u.Telefono,
                    u.Vehiculos.SelectMany(v => v.Citas).Count()))
                .ToListAsync();
        }

        public async Task<ClienteDto?> ObtenerPorIdAsync(int id)
        {
            return await _contexto.Usuarios
                .AsNoTracking()
                .Where(u => u.Id == id && u.Rol == Usuario.ROL_CLIENTE)
                .Select(u => new ClienteDto(u.Id, u.Rol, u.Nombre, u.Apellido, u.Correo, u.Telefono,
                    u.Vehiculos.SelectMany(v => v.Citas).Count()))
                .FirstOrDefaultAsync();
        }

        public async Task<bool> ActualizarAsync(int id, GuardarClienteDto dto)
        {
            var cliente = await _contexto.Usuarios.FirstOrDefaultAsync(u => u.Id == id && u.Rol == Usuario.ROL_CLIENTE);
            if (cliente is null)
            {
                return false;
            }

            string correo = Usuario.NormalizarCorreo(dto.Correo);
            string telefono = Usuario.NormalizarTelefono(dto.Telefono);

            // 409: el correo y el teléfono no pueden pertenecer a otra cuenta.
            await ValidadorUsuarios.ValidarDatosUnicosAsync(_contexto, correo, telefono, id);

            cliente.Nombre = dto.Nombre.Trim();
            cliente.Apellido = dto.Apellido.Trim();
            cliente.Correo = correo;
            cliente.Telefono = telefono;
            await ValidadorUsuarios.GuardarAsync(_contexto);   // EF detecta qué cambió y genera el UPDATE
            return true;
        }

        public async Task<bool> EliminarAsync(int id)
        {
            var cliente = await _contexto.Usuarios.FirstOrDefaultAsync(u => u.Id == id && u.Rol == Usuario.ROL_CLIENTE);
            if (cliente is null)
            {
                return false;
            }

            // La base de datos borra también sus vehículos, citas, servicios, abonos, facturas y líneas (ON DELETE CASCADE).
            _contexto.Usuarios.Remove(cliente);
            await _contexto.SaveChangesAsync();
            return true;
        }
    }
}
