import { ApiGalgo } from './apiGalgo.js';
import { ROLES, tienePermiso } from './catalogo.js';
import { URL_API } from './config.js';
import { DialogoAbono } from './dialogoAbono.js';
import { DialogoCliente } from './dialogoCliente.js';
import { DialogoFactura } from './dialogoFactura.js';
import { DialogoUsuario } from './dialogoUsuario.js';
import { MenuSesion } from './menu.js';
import { PestanaCitas } from './pestanaCitas.js';
import { PestanaClientes } from './pestanaClientes.js';
import { PestanaFacturas } from './pestanaFacturas.js';
import { PestanaReportes } from './pestanaReportes.js';
import { PestanaUsuarios } from './pestanaUsuarios.js';
import { Sesion } from './sesion.js';

// Clave con la que se recuerda la última pestaña vista.
const CLAVE_PESTANA = 'galgo_pestana';

// Controla las pestañas (Citas, Clientes, Facturas, Reportes, Usuarios) del panel. Cada usuario ve solo las de su rol.
class PanelAdministrador {
    #pestanas = [...document.querySelectorAll('.tabs [role=tab]')];

    // permitidas: ids de los paneles que el rol puede ver. Las demás pestañas se ocultan.
    iniciar(permitidas) {
        for (const pestana of this.#pestanas) {
            if (!permitidas.includes(pestana.dataset.panel)) {
                pestana.hidden = true;
            }
        }
        this.#pestanas = this.#pestanas.filter((pestana) => permitidas.includes(pestana.dataset.panel));

        for (const pestana of this.#pestanas) {
            pestana.addEventListener('click', () => this.mostrarPestana(pestana.dataset.panel));
        }

        // Se recuerda la última pestaña vista (por ejemplo, al volver desde una factura).
        this.mostrarPestana(sessionStorage.getItem(CLAVE_PESTANA) ?? 'p-citas');
    }

    mostrarPestana(idPanel) {
        if (!this.#pestanas.some((p) => p.dataset.panel === idPanel)) {
            idPanel = 'p-citas';
        }

        for (const pestana of this.#pestanas) {
            const activa = pestana.dataset.panel === idPanel;
            pestana.setAttribute('aria-selected', String(activa));
            document.getElementById(pestana.dataset.panel).hidden = !activa;
        }
        sessionStorage.setItem(CLAVE_PESTANA, idPanel);
    }
}

// ───────── Punto de entrada ─────────

const sesion = new Sesion();
const api = new ApiGalgo(URL_API, sesion);
new MenuSesion(sesion).pintar();

// Entra el maestro y el personal (no los clientes). La API vuelve a comprobar el rol en cada solicitud.
const usuario = sesion.requerirPersonal();
if (usuario) {
    const rol = usuario.rol;
    const puede = (permiso) => tienePermiso(rol, permiso);

    document.getElementById('panel-rol').textContent = `${usuario.nombre} ${usuario.apellido} · ${ROLES[rol] ?? rol}`;

    const panel = new PanelAdministrador();

    // Crea solo las pestañas que el rol del usuario puede usar.
    const paginaFacturas = puede('facturas.ver') ? new PestanaFacturas(api, { puedeEnviar: puede('facturas.crear') }) : null;
    const paginaReportes = puede('reportes.ver') ? new PestanaReportes(api) : null;

    const paginaCitas = new PestanaCitas(api, {
        alCambiarCitas: () => paginaReportes?.pintarResumenes(),
        alFacturar: (cita) => dialogoFactura.abrir(cita),
        alSolicitarAbono: (cita) => dialogoAbono.abrir(cita),
        permisos: {
            gestionar: puede('citas.gestionar'),
            facturar: puede('facturas.crear'),
            solicitarAbono: puede('abonos.solicitar'),
            cobrarAbono: puede('abonos.cobrar'),
            verFacturas: puede('facturas.ver')
        }
    });

    const dialogoFactura = new DialogoFactura(api, {
        // Se creó una factura: se recargan citas y facturas, y se muestra la pestaña de facturas.
        alCrearFactura: async (factura) => {
            await Promise.all([paginaCitas.recargar(), paginaFacturas?.recargar(`Factura ${factura.numero} creada.`)]);
            paginaReportes?.pintarResumenes();
            panel.mostrarPestana('p-facturas');
        }
    });

    // Se pidió un abono: se recargan las citas para que aparezca en la lista de abonos.
    const dialogoAbono = new DialogoAbono(api, {
        alSolicitar: async (cita) => {
            await paginaCitas.recargar();
            paginaCitas.mostrarExito(`Abono solicitado para la cita ${cita.codigo}. Cuando el cliente pague, caja lo registra.`);
        }
    });

    const dialogoCliente = new DialogoCliente(api, {
        alGuardar: () => paginaClientes?.recargar('Datos del cliente actualizados.')
    });

    const paginaClientes = puede('clientes.ver')
        ? new PestanaClientes(api, {
            alEditar: (cliente) => dialogoCliente.abrir(cliente),
            puedeEliminar: puede('clientes.eliminar'),
            // Al eliminar un cliente la base borra también sus citas y facturas: se recargan.
            alEliminar: async () => {
                await Promise.all([paginaCitas.recargar(), paginaFacturas?.recargar()]);
                paginaReportes?.pintarResumenes();
            }
        })
        : null;

    const dialogoUsuario = new DialogoUsuario(api, {
        alGuardar: (mensaje) => paginaUsuarios?.recargar(mensaje)
    });

    const paginaUsuarios = puede('usuarios.gestionar')
        ? new PestanaUsuarios(api, { alEditar: (personal) => dialogoUsuario.abrir(personal) })
        : null;

    // Pestañas que ve este rol.
    const permitidas = ['p-citas'];
    if (paginaClientes) permitidas.push('p-clientes');
    if (paginaFacturas) permitidas.push('p-facturas');
    if (paginaReportes) permitidas.push('p-reportes');
    if (paginaUsuarios) permitidas.push('p-usuarios');

    panel.iniciar(permitidas);
    if (puede('facturas.crear')) dialogoFactura.iniciar();
    if (puede('abonos.solicitar')) dialogoAbono.iniciar();
    if (paginaClientes) dialogoCliente.iniciar();
    if (paginaUsuarios) dialogoUsuario.iniciar();
    paginaReportes?.iniciar();

    // Carga inicial: cada pestaña trae sus datos de la API; después se pinta el resumen de reportes.
    await Promise.all([paginaCitas, paginaClientes, paginaFacturas, paginaUsuarios].filter(Boolean).map((pagina) => pagina.iniciar()));
    paginaReportes?.pintarResumenes();
}
