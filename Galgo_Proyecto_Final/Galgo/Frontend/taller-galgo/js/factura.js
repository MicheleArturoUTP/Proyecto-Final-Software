import { ApiGalgo, ErrorApi } from './apiGalgo.js';
import { tienePermiso } from './catalogo.js';
import { URL_API } from './config.js';
import { boton, crear, saltoDeLinea } from './dom.js';
import { formatearFecha, formatearMoneda, nombreCompleto } from './formato.js';
import { MenuSesion } from './menu.js';
import { Sesion } from './sesion.js';

// Página "Factura": muestra la factura, sus abonos y el saldo a pagar.
class PaginaFactura {
    #api;
    #sesion;
    #elementos;

    constructor(api, sesion) {
        this.#api = api;
        this.#sesion = sesion;
        this.#elementos = {
            mensaje: document.getElementById('mensaje'),
            zona: document.getElementById('factura-zona')
        };
    }

    async iniciar() {
        const usuario = this.#sesion.requerir();   // Cualquier usuario con sesión; la API decide si la factura es suya
        if (!usuario) {
            return;
        }

        const id = new URLSearchParams(location.search).get('id');
        if (!/^\d+$/.test(id ?? '')) {
            this.#mostrarNoEncontrada(usuario);
            return;
        }

        await this.#ejecutar(async () => {
            try {
                const factura = await this.#api.obtenerFactura(id);
                this.#dibujar(factura, usuario);
            } catch (error) {
                if (error instanceof ErrorApi && error.estado === 404) {
                    this.#mostrarNoEncontrada(usuario);
                    return;
                }
                throw error;
            }
        });
    }

    // ───────── Dibujo de la factura ─────────

    #dibujar(factura, usuario) {
        const esPersonal = usuario.rol !== 'cliente';

        const filas = factura.items.map((item) =>
            crear('tr', {},
                crear('td', { texto: item.descripcion }),
                crear('td', { texto: String(item.cantidad) }),
                crear('td', { texto: formatearMoneda(item.precio) }),
                crear('td', { texto: formatearMoneda(item.cantidad * item.precio) })));

        const totales = crear('p', { clase: 'totales' }, 'Subtotal: ', crear('strong', { texto: formatearMoneda(factura.subtotal) }));
        if (factura.itbms > 0) {
            totales.append(saltoDeLinea(), 'ITBMS (7%): ', crear('strong', { texto: formatearMoneda(factura.itbms) }));
        }
        totales.append(saltoDeLinea(), 'Total: ', crear('strong', { texto: formatearMoneda(factura.total) }));

        // Abonos: detalle del artículo comprado, lo abonado y lo que falta por pagar. Sin abonos solo queda el total.
        const bloqueAbonos = factura.abonos.length > 0 ? this.#crearBloqueAbonos(factura) : null;

        const documento = crear('article', { clase: 'factura-doc' },
            crear('h1', { texto: `Factura ${factura.numero}` }),
            crear('p', {}, crear('strong', { texto: 'Servicios Galgo' })),
            crear('p', {},
                `Fecha: ${formatearFecha(factura.fecha)}`, saltoDeLinea(),
                `Cliente: ${nombreCompleto(factura.cliente)}`, saltoDeLinea(),
                `Vehículo: ${factura.vehiculo}`, saltoDeLinea(),
                `Cita: ${factura.codigoCita}`),
            crear('div', { clase: 'tabla-envoltura' },
                crear('table', {},
                    crear('thead', {}, crear('tr', {},
                        crear('th', { texto: 'Descripción' }),
                        crear('th', { texto: 'Cant.' }),
                        crear('th', { texto: 'Precio' }),
                        crear('th', { texto: 'Importe' }))),
                    crear('tbody', {}, ...filas))),
            totales,
            ...(bloqueAbonos ? [bloqueAbonos] : []));

        // Botones que no salen al imprimir: caja o el maestro envían la factura; el cliente pide que se la envíen.
        const acciones = crear('p', { clase: 'acciones no-imprimir' },
            boton('Imprimir', 'boton', () => window.print()),
            ...this.#botonCorreo(factura, usuario),
            crear('a', { clase: 'boton boton-oscuro', texto: 'Volver', atributos: { href: esPersonal ? 'panel.html' : 'mis-citas.html' } }));

        this.#elementos.zona.replaceChildren(documento, acciones);
    }

    // Sección "Abonos recibidos" con el saldo final que debe pagar el cliente.
    #crearBloqueAbonos(factura) {
        const filas = factura.abonos.map((abono) =>
            crear('tr', {},
                crear('td', { texto: abono.articulo }),
                crear('td', { texto: String(abono.cantidad) }),
                crear('td', { texto: formatearMoneda(abono.precioUnitario) }),
                crear('td', { texto: abono.recibidoEn ? formatearFecha(abono.recibidoEn) : '' }),
                crear('td', { texto: '-' + formatearMoneda(abono.monto) })));

        const saldoAFavor = factura.saldo < 0;
        const resumen = crear('p', { clase: 'totales' },
            'Total de la factura: ', crear('strong', { texto: formatearMoneda(factura.total) }), saltoDeLinea(),
            'Abonos recibidos: ', crear('strong', { texto: '-' + formatearMoneda(factura.totalAbonado) }), saltoDeLinea(),
            saldoAFavor ? 'Saldo a favor del cliente: ' : 'Saldo a pagar: ',
            crear('strong', { clase: 'saldo-final', texto: formatearMoneda(Math.abs(factura.saldo)) }));

        return crear('section', { clase: 'abonos-factura' },
            crear('h2', { texto: 'Abonos recibidos' }),
            crear('div', { clase: 'tabla-envoltura' },
                crear('table', {},
                    crear('thead', {}, crear('tr', {},
                        crear('th', { texto: 'Artículo comprado' }),
                        crear('th', { texto: 'Cant.' }),
                        crear('th', { texto: 'Precio unit.' }),
                        crear('th', { texto: 'Fecha del abono' }),
                        crear('th', { texto: 'Abono' }))),
                    crear('tbody', {}, ...filas))),
            resumen);
    }

    // Caja y el maestro envían la factura; el cliente pide que se la envíen; el demás personal solo la ve.
    #botonCorreo(factura, usuario) {
        if (usuario.rol === 'cliente') {
            return [boton('Enviar a mi correo', 'boton boton-oscuro', () => this.#pedirPorCorreo(factura))];
        }
        return tienePermiso(usuario.rol, 'facturas.crear')
            ? [boton('Enviar por correo al cliente', 'boton boton-oscuro', (evento) => this.#enviar(factura, evento.currentTarget))]
            : [];
    }

    #mostrarNoEncontrada(usuario) {
        const volver = usuario.rol !== 'cliente' ? 'panel.html' : 'mis-citas.html';
        this.#elementos.zona.replaceChildren(crear('div', { clase: 'aviso' },
            'No encontramos esa factura o no te pertenece. ',
            crear('a', { texto: 'Volver', atributos: { href: volver } }), '.'));
    }

    // ───────── Acciones del usuario ─────────

    async #enviar(factura, botonEnviar) {
        botonEnviar.disabled = true;   // Enviar puede tardar varios segundos: evita que un doble clic mande dos correos
        await this.#ejecutar(async () => {
            await this.#api.enviarFactura(factura.id);
            this.#mostrarMensaje(`La factura ${factura.numero} se envió a ${factura.cliente.correo}.`, 'exito');
        });
        botonEnviar.disabled = false;
    }

    async #pedirPorCorreo(factura) {
        await this.#ejecutar(async () => {
            await this.#api.solicitarEnvioFactura(factura.id);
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
new PaginaFactura(api, sesion).iniciar();
