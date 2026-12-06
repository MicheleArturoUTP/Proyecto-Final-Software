namespace GalgoApi.Modelos;

public partial class CitaServicio
{
    public int Id { get; set; }

    public int CitaId { get; set; }

    public string Servicio { get; set; } = null!;

    public virtual Cita Cita { get; set; } = null!;
}
