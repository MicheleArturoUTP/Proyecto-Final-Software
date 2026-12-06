namespace GalgoApi.Modelos;

public partial class Cita
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public int VehiculoId { get; set; }

    public string Tipo { get; set; } = null!;

    public DateOnly Fecha { get; set; }

    public TimeOnly Hora { get; set; }

    public string Descripcion { get; set; } = null!;

    public string Estado { get; set; } = null!;

    public string Nota { get; set; } = null!;

    public DateTime CreadaEn { get; set; }

    public virtual ICollection<Abono> Abonos { get; set; } = new List<Abono>();

    public virtual ICollection<CitaServicio> CitaServicios { get; set; } = new List<CitaServicio>();

    public virtual Factura? Factura { get; set; }

    public virtual Vehiculo Vehiculo { get; set; } = null!;
}
