namespace GalgoApi.Modelos;

public partial class Usuario
{
    public int Id { get; set; }

    public string Rol { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public string Apellido { get; set; } = null!;

    public string Correo { get; set; } = null!;

    public string? Telefono { get; set; }

    public string ClaveHash { get; set; } = null!;

    public DateTime CreadoEn { get; set; }

    public virtual ICollection<Vehiculo> Vehiculos { get; set; } = new List<Vehiculo>();
}
