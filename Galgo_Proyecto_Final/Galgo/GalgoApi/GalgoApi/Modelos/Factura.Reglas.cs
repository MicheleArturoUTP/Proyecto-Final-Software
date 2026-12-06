namespace GalgoApi.Modelos
{
    public partial class Factura
    {
        public const decimal TASA_ITBMS = 0.07m;

        // Calcula subtotal, ITBMS y total a partir de las líneas.
        public void CalcularTotales()
        {
            Subtotal = FacturaItems.Sum(i => i.Importe);
            Itbms = AplicaItbms
                ? Math.Round(Subtotal * TASA_ITBMS, 2, MidpointRounding.AwayFromZero)
                : 0m;
            Total = Subtotal + Itbms;
        }
    }
}
