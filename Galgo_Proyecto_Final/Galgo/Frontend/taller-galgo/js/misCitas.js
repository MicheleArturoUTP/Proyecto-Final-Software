import { ApiGalgo } from './apiGalgo.js';
import { TIPOS } from './catalogo.js';
import { URL_API } from './config.js';
import { boton, celda, crear, filaVacia, saltoDeLinea } from './dom.js';
import { claseEstado, formatearFecha, formatearMoneda } from './formato.js';
import { MenuSesion } from './menu.js';
import { Sesion } from './sesion.js';

// Página "Mis citas": el cliente ve el estado de sus citas y sus facturas.
class PaginaMisCitas {
    #api;
    #sesion;
    #elementos;
    #citas = [];
    #facturas = [];

    constructor(api, sesion) {
        this.#api = api;
        this.#sesion = sesion;
        this.#elementos = {
            mensaje: document.getElementById('mensaje'),
            cuerpoTabla: document.getElementById('tabla-mis-citas')
        };
    }

    async iniciar() {
        // Solo los clientes tienen "Mis citas".
        if (!this.#sesion.requerir('cliente')) {
            return;
        }

        await this.#ejecutar(() => this.#cargar());
    }

    // ───────── Carga de datos ─────────

    // Trae las citas y las facturas del cliente (la API filtra con el token: solo ve lo suyo).
    async #cargar() {
        [this.#citas, this.#facturas] = await Promise.all([
            this.#api.obtenerMisCitas(),
            this.#api.obtenerMisFacturas()
        ]);

        const cuerpo = this.#elementos.cuerpoTabla;
        cuerpo.replaceChildren();

        if (this.#citas.length === 0) {
            cuerpo.append(filaVacia(5, 'Todavía no tienes citas. Solicita la primera con el botón de arriba.'));
            return;
        }

        for (const cita of this.#citas) {
            cuerpo.append(this.#crearFila(cita));
        }
    }

    #crearFila(cita) {
        const celdaEstado = crear('td', {}, crear('strong', { clase: claseEstado(cita.estado), texto: cita.estado }));
        if (cita.nota) {
            celdaEstado.append(saltoDeLinea(), crear('span', { clase: 'ayuda', texto: cita.nota }));
        }

        // Abonos pedidos por el taller para comprar refacciones o insumos (el pago se hace en el taller).
        for (const abono of cita.abonos.filter((a) => a.estado !== 'Anulado')) {
            const texto = abono.estado === 'Recibido'
                ? `Abono recibido: ${formatearMoneda(abono.monto)} por ${abono.articulo}.`
                : `Abono solicitado: ${formatearMoneda(abono.monto)} por ${abono.articulo}. Pendiente de pago en el taller.`;
            celdaEstado.append(saltoDeLinea(), crear('span', { clase: `badge abono-${abono.estado}`, texto }));
        }

        return crear('tr', {},
            crear('td', {}, crear('strong', { texto: cita.codigo }), saltoDeLinea(), crear('span', { clase: 'ayuda', texto: TIPOS[cita.tipo] ?? cita.tipo })),
            crear('td', {}, `${cita.marca} · ${cita.color}`, saltoDeLinea(), crear('span', { clase: 'ayuda', texto: `Placa ${cita.placa}` })),
            crear('td', {}, formatearFecha(cita.fecha), saltoDeLinea(), cita.hora),
            celdaEstado,
            this.#crearCeldaFactura(cita));
    }

    #crearCeldaFactura(cita) {
        if (!cita.factura) {
            return celda('Aún no disponible');
        }

        const factura = this.#facturas.find((f) => f.id === cita.factura.id);
        const acciones = crear('div', { clase: 'fila-acciones' },
            crear('a', { clase: 'boton boton-peque boton-oscuro', texto: `Ver ${cita.factura.numero}`, atributos: { href: `factura.html?id=${cita.factura.id}` } }),
            boton('Enviar a mi correo', 'boton boton-peque', () => this.#pedirPorCorreo(cita.factura)));

        const celdaFactura = crear('td', {}, acciones);
        if (factura?.envioSolicitado) {
            celdaFactura.append(crear('span', { clase: 'ayuda', texto: 'Solicitud registrada.' }));
        }
        return celdaFactura;
    }

    // ───────── Acciones del usuario ─────────

    // El cliente pide que la factura le llegue por correo: la API registra la solicitud y el taller la envía.
    async #pedirPorCorreo(factura) {
        await this.#ejecutar(async () => {
            await this.#api.solicitarEnvioFactura(factura.id);
            await this.#cargar();
            this.#mostrarMensaje(`Registramos tu solicitud: el taller verá que pediste la factura ${factura.numero} por correo y te la enviará.`, 'exito');
        });
    }

    // ───────── Métodos de apoyo ─────────

    // Ejecuta una acción y, si falla, muestra el error en pantalla.
    async #ejecutar(accion) {
        this.#ocultarMensaje();
        try {
            await accion();
        } catch (error) {
            this.#mostrarMensaje(error.message, 'error');
        }
    }

    #mostrarMensaje(texto, tipo) {
        const mensaje = this.#elementos.mensaje;
        mensaje.textContent = texto;
        mensaje.className = `mensaje mensaje-${tipo}`;
        mensaje.hidden = false;
    }

    #ocultarMensaje() {
        this.#elementos.mensaje.hidden = true;
    }
}

// ───────── Punto de entrada ─────────

const sesion = new Sesion();
const api = new ApiGalgo(URL_API, sesion);
new MenuSesion(sesion).pintar();
new PaginaMisCitas(api, sesion).iniciar();
