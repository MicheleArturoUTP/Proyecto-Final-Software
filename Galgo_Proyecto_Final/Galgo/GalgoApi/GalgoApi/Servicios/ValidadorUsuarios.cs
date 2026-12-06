using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.Excepciones;

namespace GalgoApi.Servicios
{
    // Comprueba que el correo y el teléfono no estén repetidos (lo usan registro, perfil, clientes y personal).
    internal static class ValidadorUsuarios
    {
        // 409: el correo y el teléfono no pueden ser de otra cuenta. idActual es la cuenta que se edita (0 al crear).
        public static async Task ValidarDatosUnicosAsync(ContextoGalgo contexto, string correo, string? telefono, int idActual)
        {
            bool correoRepetido = await contexto.Usuarios.AnyAsync(u => u.Correo == correo && u.Id != idActual);
            if (correoRepetido)
            {
                throw new ExcepcionConflicto($"El correo '{correo}' ya pertenece a otra cuenta.");
            }

            if (telefono is not null)
            {
                bool telefonoRepetido = await contexto.Usuarios.AnyAsync(u => u.Telefono == telefono && u.Id != idActual);
                if (telefonoRepetido)
                {
                    throw new ExcepcionConflicto($"El teléfono '{telefono}' ya pertenece a otra cuenta.");
                }
            }
        }

        // Guarda los cambios y convierte un correo o teléfono repetido en un 409.
        public static async Task GuardarAsync(ContextoGalgo contexto)
        {
            try
            {
                await contexto.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresSql.EsDuplicado(ex, "UX_Usuarios_Telefono"))
            {
                throw new ExcepcionConflicto("Ese teléfono ya pertenece a otra cuenta.");
            }
            catch (DbUpdateException ex) when (ErroresSql.EsDuplicado(ex))
            {
                throw new ExcepcionConflicto("Ese correo ya pertenece a otra cuenta.");
            }
        }
    }
}
