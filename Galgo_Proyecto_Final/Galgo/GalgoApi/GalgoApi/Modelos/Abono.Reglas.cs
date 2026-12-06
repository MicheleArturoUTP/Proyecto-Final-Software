namespace GalgoApi.Modelos
{
    public partial class Abono
    {
        // Estados de un abono.
        public const string ESTADO_SOLICITADO = "Solicitado";   // Se le pidió al cliente; aún no paga
        public const string ESTADO_RECIBIDO = "Recibido";       // El cliente pagó: se descuenta en la factura
        public const string ESTADO_ANULADO = "Anulado";         // El cliente compra por su cuenta o se devolvió

        // Costo total del artículo (cantidad por precio). El abono nunca puede ser mayor.
        public decimal CostoTotal
        {
            get { return Cantidad * PrecioUnitario; }
        }

        // Texto de la línea de factura que detalla el artículo comprado por el taller.
        public string DescripcionFactura
        {
            get
            {
                const string sufijo = " (comprado por el taller)";
                string articulo = Articulo.Length > 200 - sufijo.Length ? Articulo[..(200 - sufijo.Length)] : Articulo;
                return articulo + sufijo;
            }
        }
    }
}
