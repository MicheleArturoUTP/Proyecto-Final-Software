namespace GalgoApi.Modelos;

public partial class Factura
{
    public int Id { get; set; }

    public string Numero { get; set; } = null!;

    public int CitaId { get; set; }

    public DateOnly Fecha { get; set; }

    public bool AplicaItbms { get; set; }

    public decimal Subtotal { get; set; }

    public decimal Itbms { get; set; }

    public decimal Total { get; set; }

    public DateTime? EnvioSolicitado { get; set; }

    public DateTime? EnviadaFecha { get; set; }

    public virtual Cita Cita { get; set; } = null!;

    public virtual ICollection<FacturaItem> FacturaItems { get; set; } = new List<FacturaItem>();
}
