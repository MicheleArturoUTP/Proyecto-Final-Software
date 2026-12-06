namespace GalgoApi.Modelos;

public partial class Abono
{
    public int Id { get; set; }

    public int CitaId { get; set; }

    public string Articulo { get; set; } = null!;

    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal Monto { get; set; }

    public string Estado { get; set; } = null!;

    public DateTime SolicitadoEn { get; set; }

    public DateTime? RecibidoEn { get; set; }

    public virtual Cita Cita { get; set; } = null!;
}
