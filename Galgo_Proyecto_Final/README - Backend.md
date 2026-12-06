# Servicios Galgo — API, sitio web y base de datos

Sistema para un taller mecánico: los clientes piden citas y el personal las gestiona, cobra abonos y emite facturas.
Funciona en tres partes: **SQL Server → API .NET → sitio HTML/CSS/JS**.

```
Galgo/
├─ GalgoDb.sql                 Script que crea la base de datos completa
├─ GalgoApi/                   API en .NET 10 (abrir GalgoApi.slnx)
│  └─ GalgoApi/
│     ├─ Controladores/        Reciben las peticiones y devuelven la respuesta
│     ├─ Servicios/            Reglas del negocio
│     ├─ DTOs/                 Datos que entran y salen, con sus validaciones
│     ├─ Modelos/              Tablas de la base y sus reglas (archivos *.Reglas.cs)
│     ├─ Datos/                Conexión con la base (ContextoGalgo)
│     └─ Excepciones/          Errores del negocio (400, 403, 409, 503)
└─ Frontend/taller-galgo/      Sitio web (una clase de JavaScript por página)
```

## Cómo ejecutarlo
1. **Base de datos:** abra `GalgoDb.sql` en SSMS y ejecútelo (F5). Si ya existe una base `GalgoDb`, la borra.
   Si su servidor no se llama como el de `ConnectionStrings:GalgoDb` en `appsettings.json`, cambie ese nombre.
2. **API:** abra `GalgoApi/GalgoApi.slnx` en Visual Studio y ejecútela. Queda en `https://localhost:7002`
   (Swagger en `/swagger`). Si el navegador no confía en el certificado: `dotnet dev-certs https --trust`.
3. **Sitio:** abra `Frontend/taller-galgo` en VS Code y use *Live Server* (puerto 5500).
4. **Correo (opcional):** para enviar facturas, configure con user-secrets `Smtp:Servidor`, `Smtp:Puerto`,
   `Smtp:RemitenteCorreo`, `Smtp:Usuario` y `Smtp:Clave` (con Gmail, una contraseña de aplicación).
   Sin esto todo funciona, menos el envío de correos. Se prueba en Swagger con `POST /api/correo/prueba`.

Usuario inicial: **admin@galgo.com / Admin123** (lo crea la API al arrancar).

## Roles
| Actividad | Maestro | Recepción | Mecánico | Caja |
|---|:-:|:-:|:-:|:-:|
| Ver citas | ✔ | ✔ | ✔ | ✔ |
| Aprobar citas, cambiar estado y nota | ✔ | ✔ | ✔ | |
| Ver y editar clientes | ✔ | ✔ | | |
| Eliminar clientes | ✔ | | | |
| Solicitar abono | ✔ | ✔ | ✔ | |
| Registrar abono recibido | ✔ | | | ✔ |
| Ver facturas | ✔ | ✔ | | ✔ |
| Crear y enviar facturas | ✔ | | | ✔ |
| Descargar reportes | ✔ | | | ✔ |
| Crear usuarios del personal | ✔ | | | |

Los permisos están en `Modelos/Usuario.Reglas.cs` (API) y en `js/catalogo.js` (sitio).

## Reglas principales
- **Horario:** lunes a viernes 8:00–16:00 y sábado 8:00–11:00; citas de una hora, sin repetir fecha y hora.
- **Datos únicos:** el correo, el teléfono y la placa no se pueden repetir.
- **Solo letras:** nombre, apellido, marca y color no aceptan números ni símbolos.
- **Marca y color:** se eligen de una lista; con "Otra marca" / "Otro color" se escriben a mano.
- **Precios:** cada servicio tiene un precio de lista (`PRECIOS` en `js/catalogo.js`). Al facturar se propone ese precio y se puede cambiar.
- **Abonos:** si el taller compra una refacción, pide un abono al cliente. Los abonos pagados se descuentan en la factura.
- **Factura:** la API calcula subtotal, ITBMS (7 %) y total. Una sola factura por cita.

## Antes de publicar
- Cambie `Jwt:Clave` y la clave de `AdminInicial` (user-secrets o variables de entorno).
- Ponga en `Cors:Origenes` la dirección real del sitio.
