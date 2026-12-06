import { precioDeServicio, TASA_ITBMS } from './catalogo.js';
import { boton, crear } from './dom.js';
import { formatearMoneda } from './formato.js';

// Ventana para crear la factura de una cita. Propone el precio de lista de cada servicio (se puede cambiar).
// Los artículos comprados con abono los agrega la API; el total que se ve aquí es solo una vista previa.
export class DialogoFactura {
    #api;
    #elementos;
    #cita = null;
    #abonado = 0;   // Abonos ya recibidos de esta cita: se muestran descontados en la vista previa
    #articulos = [];   // Abonos recibidos: la API los agrega como líneas de la factura
    #alCrearFactura;   // Avisa al panel que se creó una factura, para recargar las tablas

    constructor(api, { alCrearFactura }) {
        this.#api = api;
        this.#alCrearFactura = alCrearFactura;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-factura'),
            dialogo: document.getElementById('dlg-factura'),
            formulario: document.getElementById('form-factura'),
            titulo: document.getElementById('fact-titulo'),
            contenedorLineas: document.getElementById('fact-items'),
            casillaItbms: document.getElementById('fact-itbms'),
            totales: document.getElementById('fact-totales'),
            botonAgregar: document.getElementById('fact-agregar'),
            botonCancelar: document.getElementById('fact-cancelar')
        };
    }

    iniciar() {
        this.#elementos.botonAgregar.addEventListener('click', () => this.#agregarLinea());
        this.#elementos.botonCancelar.addEventListener('click', () => this.#elementos.dialogo.close());
        this.#elementos.casillaItbms.addEventListener('change', () => this.#mostrarTotales());
        this.#elementos.formulario.addEventListener('submit', (evento) => this.#guardar(evento));
    }

    // El panel lo llama al pulsar "Facturar" en una cita.
    abrir(cita) {
        this.#cita = cita;
        this.#ocultarMensaje();
        this.#elementos.titulo.textContent = `Nueva factura · ${cita.codigo}`;
        this.#elementos.casillaItbms.checked = true;

        this.#elementos.contenedorLineas.replaceChildren();
        const descripciones = cita.servicios.length > 0 ? cita.servicios : [''];
        for (const descripcion of descripciones) {
            this.#agregarLinea(descripcion);
        }

        // Artículos comprados con abono (solo se muestran; la API los agrega a la factura).
        this.#articulos = cita.abonos.filter((a) => a.estado === 'Recibido');
        const abonado = this.#articulos.reduce((suma, a) => suma + a.monto, 0);
        this.#abonado = Math.round(abonado * 100) / 100;

        // Si ya hay artículos con abono, la línea vacía de servicios no hace falta.
        if (cita.servicios.length === 0 && this.#articulos.length > 0) {
            this.#elementos.contenedorLineas.firstElementChild.remove();
        }

        if (cita.abonos.some((a) => a.estado === 'Solicitado')) {
            this.#mostrarMensaje('Esta cita tiene abonos pendientes de pago. Registre el pago o anule el abono antes de facturar.', 'error');
        }

        this.#mostrarTotales();
        this.#elementos.dialogo.showModal();
    }

    // ───────── Acciones del usuario ─────────

    async #guardar(evento) {
        evento.preventDefault();   // Evita que el formulario cierre el diálogo o recargue la página

        const lineas = this.#leerLineas();
        const errores = this.#validar(lineas);
        if (errores.length > 0) {
            this.#mostrarMensaje(errores.join('\n'), 'error');
            return;
        }

        await this.#ejecutar(async () => {
            // Solo se envían las líneas y si lleva ITBMS: los totales los calcula la API.
            const factura = await this.#api.crearFactura({
                citaId: this.#cita.id,
                aplicaItbms: this.#elementos.casillaItbms.checked,
                items: lineas
            });
            this.#elementos.dialogo.close();
            await this.#alCrearFactura(factura);
        });
    }

    // ───────── Métodos de apoyo ─────────

    #agregarLinea(descripcion = '', cantidad = 1, precio = '') {
        const campoDescripcion = crear('input', { atributos: { type: 'text', maxlength: '200', placeholder: 'Descripción', 'aria-label': 'Descripción' } });
        campoDescripcion.value = descripcion;
        const campoCantidad = crear('input', { atributos: { type: 'number', min: '1', max: '1000', step: '1', 'aria-label': 'Cantidad' } });
        campoCantidad.value = String(cantidad);
        const campoPrecio = crear('input', { atributos: { type: 'number', min: '0', max: '99999.99', step: '0.01', placeholder: '0.00', 'aria-label': 'Precio' } });
        campoPrecio.value = precio === '' ? '' : String(precio);

        const linea = crear('div', { clase: 'item-factura' },
            campoDescripcion, campoCantidad, campoPrecio,
            boton('Quitar', 'boton boton-peque boton-oscuro', () => {
                linea.remove();
                this.#mostrarTotales();
            }));

        // Si la descripción es un servicio del catálogo, se propone su precio de lista.
        const proponerPrecioDeLista = () => {
            const deLista = precioDeServicio(campoDescripcion.value);
            campoPrecio.title = deLista === undefined ? '' : `Precio de lista: ${formatearMoneda(deLista)} (se puede cambiar)`;
            if (deLista !== undefined) {
                campoPrecio.value = deLista.toFixed(2);
            }
        };
        campoDescripcion.addEventListener('input', proponerPrecioDeLista);
        if (precio === '') {
            proponerPrecioDeLista();
        }

        linea.addEventListener('input', () => this.#mostrarTotales());
        this.#elementos.contenedorLineas.append(linea);
    }

    // Lee las líneas que tienen descripción. Los nombres coinciden con GuardarItemFacturaDto.
    #leerLineas() {
        return [...this.#elementos.contenedorLineas.querySelectorAll('.item-factura')]
            .map((linea) => {
                const [descripcion, cantidad, precio] = linea.querySelectorAll('input');
                return {
                    descripcion: descripcion.value.trim(),
                    cantidad: Math.trunc(Number(cantidad.value)),
                    precio: Number(precio.value)
                };
            })
            .filter((linea) => linea.descripcion !== '');
    }

    // Validaciones del navegador (la API repite las mismas y es la que decide).
    #validar(lineas) {
        const errores = [];

        if (lineas.length === 0 && this.#articulos.length === 0) {
            errores.push('Agrega al menos una línea con descripción.');
        }
        if (lineas.length > 50) {
            errores.push('La factura no puede tener más de 50 líneas.');
        }
        if (lineas.some((l) => !(l.cantidad >= 1 && l.cantidad <= 1000) || !(l.precio >= 0 && l.precio <= 99999.99))) {
            errores.push('Cada línea necesita una cantidad entre 1 y 1000 y un precio entre 0 y 99,999.99.');
        }
        // Misma regla que la API (ServicioFacturas): no se emite una factura en cero.
        if (errores.length === 0 && this.#calcular(lineas).subtotal <= 0) {
            errores.push('La factura debe tener un total mayor que cero.');
        }

        return errores;
    }

    // Vista previa con enteros en centavos, para no arrastrar errores de decimales.
    #calcular(lineas) {
        const deArticulos = this.#articulos.reduce((suma, a) => suma + Math.round(a.cantidad * a.precioUnitario * 100), 0);
        const subtotal = deArticulos + lineas.reduce((suma, l) => suma + Math.round(l.cantidad * l.precio * 100), 0);
        const itbms = this.#elementos.casillaItbms.checked
            ? Math.floor((subtotal * Math.round(TASA_ITBMS * 100) + 50) / 100)
            : 0;

        return { subtotal: subtotal / 100, itbms: itbms / 100, total: (subtotal + itbms) / 100 };
    }

    #mostrarTotales() {
        const { subtotal, itbms, total } = this.#calcular(this.#leerLineas());
        const texto = this.#articulos.map((a) =>
            `Artículo comprado por el taller (se agrega solo): ${a.articulo} x${a.cantidad} = ${formatearMoneda(a.cantidad * a.precioUnitario)}`);
        texto.push(`Subtotal: ${formatearMoneda(subtotal)}`);
        if (this.#elementos.casillaItbms.checked) {
            texto.push(`ITBMS (7%): ${formatearMoneda(itbms)}`);
        }
        texto.push(`Total: ${formatearMoneda(total)}`);
        if (this.#abonado > 0) {
            texto.push(`Abonos recibidos: -${formatearMoneda(this.#abonado)}`);
            texto.push(`Saldo a pagar: ${formatearMoneda(total - this.#abonado)}`);
        }

        this.#elementos.totales.replaceChildren(
            ...texto.flatMap((linea, i) => (i === 0 ? [linea] : [document.createElement('br'), linea])));
    }

    // Ejecuta una acción y, si falla, muestra el error dentro del diálogo.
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
