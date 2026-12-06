using System.Globalization;
using System.Net;
using System.Text;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    // Arma el asunto y el cuerpo (texto y HTML) del correo con la factura.
    public static class FacturaCorreoPlantilla
    {
        public static string Asunto(Factura factura) => $"Factura {factura.Numero} - Servicios Galgo";

        public static string Texto(Factura factura)
        {
            var cliente = factura.Cita.Vehiculo.Cliente;
            var texto = new StringBuilder();

            texto.AppendLine("SERVICIOS GALGO");
            texto.AppendLine($"Factura {factura.Numero}");
            texto.AppendLine($"Fecha: {factura.Fecha:dd/MM/yyyy}");
            texto.AppendLine($"Cliente: {cliente.NombreCompleto}");
            texto.AppendLine($"Vehículo: {factura.Cita.Vehiculo.Descripcion}");
            texto.AppendLine($"Cita: {factura.Cita.Codigo}");
            texto.AppendLine();
            texto.AppendLine("Detalle:");

            foreach (var item in factura.FacturaItems.OrderBy(i => i.Id))
            {
                texto.AppendLine($"- {item.Descripcion} (x{item.Cantidad}) {Dinero(item.Importe)}");
            }

            texto.AppendLine();
            texto.AppendLine($"Subtotal: {Dinero(factura.Subtotal)}");
            if (factura.AplicaItbms)
            {
                texto.AppendLine($"ITBMS ({Tasa}): {Dinero(factura.Itbms)}");
            }
            texto.AppendLine($"TOTAL: {Dinero(factura.Total)}");

            var abonos = AbonosRecibidos(factura);
            if (abonos.Count > 0)
            {
                texto.AppendLine();
                texto.AppendLine("Abonos recibidos:");
                foreach (var abono in abonos)
                {
                    texto.AppendLine($"- {abono.Articulo} (x{abono.Cantidad}) {abono.RecibidoEn:dd/MM/yyyy}: -{Dinero(abono.Monto)}");
                }

                decimal saldo = factura.Total - factura.Cita.TotalAbonado;
                texto.AppendLine($"Total abonado: {Dinero(factura.Cita.TotalAbonado)}");
                texto.AppendLine(saldo >= 0
                    ? $"SALDO A PAGAR: {Dinero(saldo)}"
                    : $"SALDO A FAVOR DEL CLIENTE: {Dinero(-saldo)}");
            }

            texto.AppendLine();
            texto.AppendLine("Gracias por confiar en Servicios Galgo.");

            return texto.ToString();
        }

        public static string Html(Factura factura)
        {
            var cliente = factura.Cita.Vehiculo.Cliente;
            var html = new StringBuilder();

            html.Append("<div style=\"font-family:Arial,Helvetica,sans-serif;font-size:14px;color:#222;max-width:640px\">");
            html.Append("<h2 style=\"margin:0 0 4px 0\">SERVICIOS GALGO</h2>");
            html.Append($"<p style=\"margin:0 0 12px 0\"><strong>Factura {E(factura.Numero)}</strong></p>");
            html.Append("<p style=\"margin:0 0 12px 0\">");
            html.Append($"Fecha: {factura.Fecha:dd/MM/yyyy}<br>");
            html.Append($"Cliente: {E(cliente.NombreCompleto)}<br>");
            html.Append($"Vehículo: {E(factura.Cita.Vehiculo.Descripcion)}<br>");
            html.Append($"Cita: {E(factura.Cita.Codigo)}</p>");

            html.Append("<table style=\"border-collapse:collapse;width:100%\">");
            html.Append("<tr style=\"background:#f0f0f0\"><th align=\"left\" style=\"padding:6px\">Descripción</th>");
            html.Append("<th align=\"right\" style=\"padding:6px\">Cant.</th><th align=\"right\" style=\"padding:6px\">Precio</th>");
            html.Append("<th align=\"right\" style=\"padding:6px\">Importe</th></tr>");

            foreach (var item in factura.FacturaItems.OrderBy(i => i.Id))
            {
                html.Append("<tr>");
                html.Append($"<td style=\"padding:6px;border-bottom:1px solid #ddd\">{E(item.Descripcion)}</td>");
                html.Append($"<td align=\"right\" style=\"padding:6px;border-bottom:1px solid #ddd\">{item.Cantidad}</td>");
                html.Append($"<td align=\"right\" style=\"padding:6px;border-bottom:1px solid #ddd\">{Dinero(item.Precio)}</td>");
                html.Append($"<td align=\"right\" style=\"padding:6px;border-bottom:1px solid #ddd\">{Dinero(item.Importe)}</td>");
                html.Append("</tr>");
            }
            html.Append("</table>");

            html.Append("<p style=\"text-align:right;margin:12px 0\">");
            html.Append($"Subtotal: <strong>{Dinero(factura.Subtotal)}</strong><br>");
            if (factura.AplicaItbms)
            {
                html.Append($"ITBMS ({Tasa}): <strong>{Dinero(factura.Itbms)}</strong><br>");
            }
            html.Append($"Total: <strong>{Dinero(factura.Total)}</strong>");
            html.Append("</p>");

            var abonos = AbonosRecibidos(factura);
            if (abonos.Count > 0)
            {
                html.Append("<h3 style=\"margin:16px 0 6px 0\">Abonos recibidos</h3><ul style=\"margin:0 0 8px 18px;padding:0\">");
                foreach (var abono in abonos)
                {
                    html.Append($"<li>{E(abono.Articulo)} (x{abono.Cantidad}) {abono.RecibidoEn:dd/MM/yyyy}: -{Dinero(abono.Monto)}</li>");
                }
                html.Append("</ul>");

                decimal saldo = factura.Total - factura.Cita.TotalAbonado;
                html.Append("<p style=\"text-align:right;margin:8px 0\">");
                html.Append($"Total abonado: <strong>{Dinero(factura.Cita.TotalAbonado)}</strong><br>");
                html.Append(saldo >= 0
                    ? $"Saldo a pagar: <strong>{Dinero(saldo)}</strong>"
                    : $"Saldo a favor del cliente: <strong>{Dinero(-saldo)}</strong>");
                html.Append("</p>");
            }

            html.Append("<p style=\"margin-top:20px;color:#555\">Gracias por confiar en Servicios Galgo.</p>");
            html.Append("</div>");

            return html.ToString();
        }

        // ───────── Apoyo ─────────

        // "7%" siempre igual, sin depender de la cultura del servidor.
        private static string Tasa => (Factura.TASA_ITBMS * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";

        private static List<Abono> AbonosRecibidos(Factura factura) =>
            factura.Cita.Abonos.Where(a => a.Estado == Abono.ESTADO_RECIBIDO).OrderBy(a => a.Id).ToList();

        // Todo texto que escribió una persona se escapa antes de ir dentro del HTML.
        private static string E(string valor) => WebUtility.HtmlEncode(valor);

        private static string Dinero(decimal valor) => "B/. " + valor.ToString("F2", CultureInfo.InvariantCulture);
    }
}
