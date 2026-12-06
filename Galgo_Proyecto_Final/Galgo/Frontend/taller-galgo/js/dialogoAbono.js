import { formatearMoneda } from './formato.js';

// Ventana para pedir un abono al cliente por una refacción o insumo (no puede superar el costo del artículo).
export class DialogoAbono {
    #api;
    #elementos;
    #cita = null;
    #alSolicitar;   // Avisa al panel que se pidió un abono, para recargar las citas

    constructor(api, { alSolicitar }) {
        this.#api = api;
        this.#alSolicitar = alSolicitar;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-abono'),
            dialogo: document.getElementById('dlg-abono'),
            formulario: document.getElementById('form-abono'),
            titulo: document.getElementById('abo-titulo'),
            articulo: document.getElementById('abo-articulo'),
            cantidad: document.getElementById('abo-cantidad'),
            precio: document.getElementById('abo-precio'),
            monto: document.getElementById('abo-monto'),
            resumen: document.getElementById('abo-resumen'),
            botonCancelar: document.getElementById('abo-cancelar')
        };
    }

    iniciar() {
        this.#elementos.formulario.addEventListener('submit', (evento) => this.#guardar(evento));
        this.#elementos.botonCancelar.addEventListener('click', () => this.#elementos.dialogo.close());
        for (const campo of [this.#elementos.cantidad, this.#elementos.precio, this.#elementos.monto]) {
            campo.addEventListener('input', () => this.#mostrarResumen());
        }
    }

    // El panel lo llama al pulsar "Solicitar abono" en una cita.
    abrir(cita) {
        this.#cita = cita;
        this.#ocultarMensaje();
        this.#elementos.titulo.textContent = `Solicitar abono · ${cita.codigo}`;
        this.#elementos.formulario.reset();
        this.#elementos.cantidad.value = '1';
        this.#mostrarResumen();
        this.#elementos.dialogo.showModal();
    }

    // ───────── Acciones del usuario ─────────

    async #guardar(evento) {
        evento.preventDefault();

        const datos = this.#leerFormulario();
        const errores = this.#validar(datos);
        if (errores.length > 0) {
            this.#mostrarMensaje(errores.join('\n'), 'error');
            return;
        }

        await this.#ejecutar(async () => {
            await this.#api.solicitarAbono(datos);
            this.#elementos.dialogo.close();
            await this.#alSolicitar(this.#cita);
        });
    }

    // ───────── Métodos de apoyo ─────────

    // Los nombres coinciden con SolicitarAbonoDto.
    #leerFormulario() {
        return {
            citaId: this.#cita.id,
            articulo: this.#elementos.articulo.value.trim(),
            cantidad: Math.trunc(Number(this.#elementos.cantidad.value)),
            precioUnitario: Number(this.#elementos.precio.value),
            monto: Number(this.#elementos.monto.value)
        };
    }

    // Validaciones del navegador (la API repite las mismas y es la que decide).
    #validar(datos) {
        const errores = [];

        if (!datos.articulo) errores.push('Escribe la refacción o el insumo.');
        if (!(datos.cantidad >= 1)) errores.push('La cantidad debe ser 1 o más.');
        if (!(datos.precioUnitario > 0)) errores.push('El precio por unidad debe ser mayor que cero.');
        if (!(datos.monto > 0)) errores.push('El abono debe ser mayor que cero.');
        if (datos.monto > this.#costo(datos) + 0.001) errores.push(`El abono no puede ser mayor al costo (${formatearMoneda(this.#costo(datos))}).`);

        return errores;
    }

    #costo(datos) {
        return Math.round(datos.cantidad * datos.precioUnitario * 100) / 100;
    }

    #mostrarResumen() {
        const datos = this.#leerFormulario();
        const costo = this.#costo(datos);
        const falta = Math.max(0, costo - datos.monto);
        this.#elementos.resumen.textContent = costo > 0 && datos.monto > 0
            ? `Costo: ${formatearMoneda(costo)} · Abono: ${formatearMoneda(datos.monto)} · Restante del artículo: ${formatearMoneda(falta)}`
            : '';
    }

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
