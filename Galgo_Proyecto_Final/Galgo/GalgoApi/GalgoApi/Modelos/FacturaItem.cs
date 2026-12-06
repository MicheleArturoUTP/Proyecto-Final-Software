namespace GalgoApi.Modelos;

public partial class FacturaItem
{
    public int Id { get; set; }

    public int FacturaId { get; set; }

    public string Descripcion { get; set; } = null!;

    public int Cantidad { get; set; }

    public decimal Precio { get; set; }

    public virtual Factura Factura { get; set; } = null!;
}
