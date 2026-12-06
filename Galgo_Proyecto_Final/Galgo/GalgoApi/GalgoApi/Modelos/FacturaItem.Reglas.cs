namespace GalgoApi.Modelos
{
    public partial class FacturaItem
    {
        public decimal Importe
        {
            get { return Cantidad * Precio; }
        }
    }
}
