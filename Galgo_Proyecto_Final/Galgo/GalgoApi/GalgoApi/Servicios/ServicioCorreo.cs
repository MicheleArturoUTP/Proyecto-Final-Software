using GalgoApi.Excepciones;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace GalgoApi.Servicios
{
    // Envía correos por SMTP. Los datos salen de la sección "Smtp" de la configuración (user-secrets):
    // Servidor, Puerto, RemitenteCorreo, Usuario y Clave. Puerto 587 usa STARTTLS y 465 usa SSL.
    public class ServicioCorreo : IServicioCorreo
    {
        private readonly IConfiguration _configuracion;
        private readonly ILogger<ServicioCorreo> _registro;

        public ServicioCorreo(IConfiguration configuracion, ILogger<ServicioCorreo> registro)
        {
            _configuracion = configuracion;
            _registro = registro;
        }

        public async Task EnviarAsync(string destino, string asunto, string cuerpo, string? html = null)
        {
            string servidor = (_configuracion["Smtp:Servidor"] ?? string.Empty).Trim();
            string remitente = (_configuracion["Smtp:RemitenteCorreo"] ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(servidor) || string.IsNullOrWhiteSpace(remitente))
            {
                throw new ExcepcionServicioNoDisponible(
                    "El envío de correo no está configurado en el servidor. Contacte al administrador del sistema.");
            }

            int puerto = _configuracion.GetValue<int>("Smtp:Puerto", 587);

            // Usuario: el configurado o, si falta, el correo remitente (así lo piden Gmail y Outlook).
            string usuario = (_configuracion["Smtp:Usuario"] ?? string.Empty).Trim();
            if (usuario.Length == 0)
            {
                usuario = remitente;
            }

            // Con Gmail se quitan los espacios de la contraseña de aplicación.
            string clave = _configuracion["Smtp:Clave"] ?? string.Empty;
            if (servidor.EndsWith("gmail.com", StringComparison.OrdinalIgnoreCase))
            {
                clave = clave.Replace(" ", string.Empty);
            }

            try
            {
                var mensaje = new MimeMessage();
                mensaje.From.Add(new MailboxAddress(_configuracion["Smtp:RemitenteNombre"] ?? "Servicios Galgo", remitente));
                mensaje.To.Add(MailboxAddress.Parse(destino));
                mensaje.Subject = asunto;

                // "Responder a": a dónde escribe el cliente si responde (el remitente suele ser un buzón que nadie lee).
                string responderA = (_configuracion["Smtp:ResponderA"] ?? string.Empty).Trim();
                if (responderA.Length > 0)
                {
                    mensaje.ReplyTo.Add(MailboxAddress.Parse(responderA));
                }

                // Texto plano siempre; si hay HTML, el correo lleva las dos versiones.
                var constructor = new BodyBuilder { TextBody = cuerpo, HtmlBody = html };
                mensaje.Body = constructor.ToMessageBody();

                using var cliente = new SmtpClient();
                cliente.Timeout = 15000;

                await cliente.ConnectAsync(servidor, puerto, ElegirCifrado(puerto));

                // Solo se autentica si hay clave (un servidor interno sin login se puede usar dejándola vacía).
                if (clave.Length > 0)
                {
                    await cliente.AuthenticateAsync(usuario, clave);
                }

                await cliente.SendAsync(mensaje);
                await cliente.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                // El detalle técnico queda en el registro del servidor; al usuario se le da un mensaje claro de qué revisar.
                _registro.LogError(ex, "No se pudo enviar el correo a {Destino} (servidor {Servidor}:{Puerto})", destino, servidor, puerto);
                throw new ExcepcionServicioNoDisponible(ExplicarFallo(ex));
            }
        }

        // Smtp:Cifrado manda; si falta, el puerto 465 cifra desde el inicio y los demás exigen STARTTLS.
        private SecureSocketOptions ElegirCifrado(int puerto)
        {
            return (_configuracion["Smtp:Cifrado"] ?? string.Empty).Trim().ToLowerInvariant() switch
            {
                "ssl" => SecureSocketOptions.SslOnConnect,
                "starttls" => SecureSocketOptions.StartTls,
                "none" => SecureSocketOptions.None,
                _ => puerto == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls
            };
        }

        // Traduce el error técnico a algo que quien administra el sistema pueda corregir.
        private static string ExplicarFallo(Exception ex)
        {
            return ex switch
            {
                ParseException => "El correo de destino no es válido.",
                MailKit.Security.AuthenticationException =>
                    "El servidor de correo rechazó el usuario o la clave. En Gmail debe usarse una contraseña de aplicación, no la clave normal.",
                NotSupportedException =>
                    "El servidor de correo no admite cifrado STARTTLS. Revise Smtp:Cifrado (None solo sirve para servidores de prueba locales).",
                SmtpCommandException => "El servidor de correo rechazó el mensaje (revise que el remitente sea el de la cuenta configurada).",
                SslHandshakeException or System.Net.Sockets.SocketException or TimeoutException or OperationCanceledException or IOException =>
                    "No se pudo conectar con el servidor de correo. Revise el servidor y el puerto (587 o 465) y la conexión a internet.",
                _ => "No se pudo enviar el correo. Intente de nuevo más tarde."
            };
        }
    }
}
