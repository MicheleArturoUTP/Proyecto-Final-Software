namespace GalgoApi.Modelos;

public partial class Vehiculo
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public string Placa { get; set; } = null!;

    public string Marca { get; set; } = null!;

    public string Color { get; set; } = null!;

    public DateTime CreadoEn { get; set; }

    public virtual ICollection<Cita> Citas { get; set; } = new List<Cita>();

    public virtual Usuario Cliente { get; set; } = null!;
}
