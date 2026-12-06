namespace GalgoApi.Modelos
{
    public partial class Vehiculo
    {
        // La placa se guarda en mayúsculas y sin espacios ni guiones.
        public static string NormalizarPlaca(string placa)
        {
            return new string(placa.Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();
        }

        // "Toyota · Rojo · AB1234": así se describe el vehículo en las facturas.
        public string Descripcion
        {
            get { return $"{Marca} · {Color} · {Placa}"; }
        }
    }
}
