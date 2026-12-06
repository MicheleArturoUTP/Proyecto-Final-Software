import { boton, celda, crear, filaVacia, saltoDeLinea } from './dom.js';
import { formatearFecha, formatearMoneda, nombreCompleto } from './formato.js';

// Pestaña "Facturas" del panel: ver, enviar por correo y revisar quién pidió su factura.
export class PestanaFacturas {
    #api;
    #elementos;
    #facturas = [];
    #puedeEnviar;   // Solo caja y el maestro envían facturas por correo

    constructor(api, { puedeEnviar }) {
        this.#api = api;
        this.#puedeEnviar = puedeEnviar;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-facturas'),
            cuerpoTabla: document.getElementById('tabla-facturas')
        };
    }

    // Facturas ya cargadas (las usa la pestaña de reportes para su resumen).
    get facturas() {
        return this.#facturas;
    }

    async iniciar() {
        await this.recargar();
    }

    // El panel lo llama cuando se crea una factura o se elimina un cliente. mensajeExito es opcional.
    async recargar(mensajeExito = null) {
        await this.#ejecutar(async () => {
            await this.#cargarFacturas();
            if (mensajeExito) {
                this.#mostrarMensaje(mensajeExito, 'exito');
            }
        });
    }

    // ───────── Carga de datos ─────────

    async #cargarFacturas() {
        this.#facturas = await this.#api.obtenerFacturas();
        const cuerpo = this.#elementos.cuerpoTabla;

        cuerpo.replaceChildren();

        if (this.#facturas.length === 0) {
            cuerpo.append(filaVacia(6, 'Todavía no hay facturas.'));
            return;
        }

        for (const factura of this.#facturas) {
            cuerpo.append(this.#crearFila(factura));
        }
    }

    #crearFila(factura) {
        return crear('tr', {},
            crear('td', {}, crear('strong', { texto: factura.numero }), saltoDeLinea(), crear('span', { clase: 'ayuda', texto: factura.codigoCita })),
            celda(nombreCompleto(factura.cliente)),
            celda(formatearFecha(factura.fecha)),
            celda(formatearMoneda(factura.total)),
            this.#crearCeldaCorreo(factura),
            crear('td', {}, crear('div', { clase: 'fila-acciones' },
                crear('a', { clase: 'boton boton-peque boton-oscuro', texto: 'Ver', atributos: { href: `factura.html?id=${factura.id}` } }),
                ...(this.#puedeEnviar ? [boton('Enviar por correo', 'boton boton-peque', (evento) => this.#enviar(factura, evento.currentTarget))] : []))));
    }

    // Muestra si el cliente pidió la factura (y aún no se le envió) o cuándo se envió.
    #crearCeldaCorreo(factura) {
        const celdaCorreo = crear('td');
        const pidio = factura.envioSolicitado
            && (!factura.enviadaFecha || new Date(factura.envioSolicitado) > new Date(factura.enviadaFecha));

        if (pidio) {
            celdaCorreo.append(crear('span', { clase: 'badge', texto: 'Cliente pidió envío' }));
        }
        if (factura.enviadaFecha) {
            celdaCorreo.append(pidio ? saltoDeLinea() : '', crear('span', { clase: 'ayuda', texto: `Enviada el ${formatearFecha(factura.enviadaFecha)}` }));
        }
        if (!pidio && !factura.enviadaFecha) {
            celdaCorreo.append('—');
        }

        return celdaCorreo;
    }

    // ───────── Acciones del usuario ─────────

    // POST /api/facturas/{id}/enviar: la API manda el correo desde el servidor.
    async #enviar(factura, botonEnviar) {
        botonEnviar.disabled = true;   // Enviar puede tardar varios segundos: evita que un doble clic mande dos correos
        await this.#ejecutar(async () => {
            await this.#api.enviarFactura(factura.id);
            await this.#cargarFacturas();
            this.#mostrarMensaje(`La factura ${factura.numero} se envió a ${factura.cliente.correo}.`, 'exito');
        });
        botonEnviar.disabled = false;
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
