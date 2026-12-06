import { ESTADOS, TIPOS } from './catalogo.js';
import { boton, celda, crear, filaVacia, saltoDeLinea } from './dom.js';
import { claseEstado, formatearFecha, formatearMoneda, nombreCompleto } from './formato.js';

// Pestaña "Citas": contadores, filtro y tabla para aprobar, cambiar estado, pedir abonos y facturar.
export class PestanaCitas {
    #api;
    #elementos;
    #citas = [];
    #alCambiarCitas;   // Avisa al panel que cambió alguna cita (para actualizar el resumen de reportes)
    #alFacturar;       // Avisa al panel que se pulsó "Facturar" en una cita
    #alSolicitarAbono; // Avisa al panel que se pulsó "Solicitar abono" en una cita
    #permisos;         // { gestionar, facturar, solicitarAbono, cobrarAbono, verFacturas }: qué puede hacer el usuario del panel

    constructor(api, { alCambiarCitas, alFacturar, alSolicitarAbono, permisos }) {
        this.#api = api;
        this.#alCambiarCitas = alCambiarCitas;
        this.#alFacturar = alFacturar;
        this.#alSolicitarAbono = alSolicitarAbono;
        this.#permisos = permisos;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-citas'),
            contadores: document.getElementById('contadores'),
            filtro: document.getElementById('filtro-estado'),
            cuerpoTabla: document.getElementById('tabla-citas')
        };
    }

    // Citas ya cargadas (las usa la pestaña de reportes para su resumen).
    get citas() {
        return this.#citas;
    }

    async iniciar() {
        this.#elementos.filtro.replaceChildren(
            new Option('Todas', ''),
            ...ESTADOS.map((estado) => new Option(estado, estado)));
        this.#elementos.filtro.addEventListener('change', () => this.#pintarTabla());

        await this.recargar();
    }

    // El panel lo llama cuando se crea una factura o se elimina un cliente, para refrescar la tabla.
    async recargar() {
        await this.#ejecutar(() => this.#cargarCitas());
    }

    // Mensaje de éxito desde fuera (por ejemplo, tras pedir un abono en el diálogo).
    mostrarExito(texto) {
        this.#mostrarMensaje(texto, 'exito');
    }

    // ───────── Carga de datos ─────────

    async #cargarCitas() {
        this.#citas = await this.#api.obtenerCitas();
        this.#pintar();
    }

    #pintar() {
        this.#pintarContadores();
        this.#pintarTabla();
    }

    #pintarContadores() {
        const cajas = [['Total', this.#citas.length], ...ESTADOS.map((e) => [e, this.#citas.filter((c) => c.estado === e).length])]
            .map(([titulo, cantidad]) => crear('div', { clase: 'contador' }, crear('strong', { texto: String(cantidad) }), titulo));

        this.#elementos.contadores.replaceChildren(...cajas);
    }

    #pintarTabla() {
        const filtro = this.#elementos.filtro.value;
        const lista = filtro ? this.#citas.filter((c) => c.estado === filtro) : this.#citas;
        const cuerpo = this.#elementos.cuerpoTabla;

        cuerpo.replaceChildren();

        if (lista.length === 0) {
            cuerpo.append(filaVacia(7, 'No hay citas con ese filtro.'));
            return;
        }

        for (const cita of lista) {
            cuerpo.append(this.#crearFila(cita));
        }
    }

    #crearFila(cita) {
        const cliente = cita.cliente;

        const celdaSolicitud = crear('td', {}, crear('strong', { texto: TIPOS[cita.tipo] ?? cita.tipo }));
        if (cita.servicios.length > 0) {
            celdaSolicitud.append(saltoDeLinea(), cita.servicios.join(', '));
        }
        celdaSolicitud.append(saltoDeLinea(), crear('span', { clase: 'ayuda', texto: cita.descripcion }));
        if (cita.abonos.length > 0) {
            celdaSolicitud.append(this.#crearListaAbonos(cita));
        }

        return crear('tr', {},
            celda(cita.codigo),
            crear('td', {}, nombreCompleto(cliente), saltoDeLinea(),
                crear('span', { clase: 'ayuda', texto: `${cliente.telefono ?? ''} · ${cliente.correo}` })),
            crear('td', {}, `${cita.marca} · ${cita.color}`, saltoDeLinea(),
                crear('span', { clase: 'ayuda', texto: `Placa ${cita.placa}` })),
            celdaSolicitud,
            crear('td', {}, formatearFecha(cita.fecha), saltoDeLinea(), cita.hora),
            this.#crearCeldaEstado(cita),
            this.#crearCeldaAcciones(cita));
    }

    // Abonos pedidos por refacciones o insumos que compra el taller, con sus botones según el rol.
    #crearListaAbonos(cita) {
        const lista = crear('div', { clase: 'abonos-cita' });

        for (const abono of cita.abonos) {
            const linea = crear('div', { clase: 'abono-linea' },
                crear('span', { texto: `${abono.articulo} (x${abono.cantidad}) · abono ${formatearMoneda(abono.monto)} ` }),
                crear('span', { clase: `badge abono-${abono.estado}`, texto: abono.estado }));

            const acciones = crear('span', { clase: 'fila-acciones' });
            if (abono.estado === 'Solicitado' && this.#permisos.cobrarAbono) {
                acciones.append(boton('Registrar pago', 'boton boton-peque', () => this.#accionAbono(cita, abono, 'recibir')));
            }
            // Solicitado: lo anula quien lo pide o cobra. Recibido: solo caja o el maestro (la API lo vuelve a comprobar).
            const puedeAnular = abono.estado === 'Solicitado'
                ? (this.#permisos.solicitarAbono || this.#permisos.cobrarAbono)
                : abono.estado === 'Recibido' && this.#permisos.cobrarAbono && !cita.factura;
            if (puedeAnular) {
                acciones.append(boton('Anular', 'boton boton-peque boton-oscuro', () => this.#accionAbono(cita, abono, 'anular')));
            }
            if (acciones.childElementCount > 0) {
                linea.append(acciones);
            }
            lista.append(linea);
        }

        return lista;
    }

    // Lista de estados y nota de la cita (se guardan al cambiarlas; caja solo las ve).
    #crearCeldaEstado(cita) {
        if (!this.#permisos.gestionar) {
            const celdaLectura = crear('td', {}, crear('strong', { clase: claseEstado(cita.estado), texto: cita.estado }));
            if (cita.nota) {
                celdaLectura.append(saltoDeLinea(), crear('span', { clase: 'ayuda', texto: cita.nota }));
            }
            return celdaLectura;
        }

        const lista = crear('select', { clase: claseEstado(cita.estado), atributos: { 'aria-label': `Estado de ${cita.codigo}` } },
            ...ESTADOS.map((estado) => new Option(estado, estado, false, estado === cita.estado)));
        lista.addEventListener('change', () => this.#guardar(cita, { estado: lista.value }));

        const nota = crear('input', {
            atributos: { type: 'text', maxlength: '300', placeholder: 'Nota para el cliente', 'aria-label': `Nota de ${cita.codigo}` }
        });
        nota.value = cita.nota;
        nota.addEventListener('change', () => this.#guardar(cita, { estado: cita.estado, nota: nota.value }));

        return crear('td', {}, lista, saltoDeLinea(), nota);
    }

    #crearCeldaAcciones(cita) {
        const acciones = crear('div', { clase: 'fila-acciones' });

        if (cita.estado === 'Pendiente' && this.#permisos.gestionar) {
            acciones.append(boton('Aprobar', 'boton boton-peque', () => this.#guardar(cita, { estado: 'Confirmada' })));
        }

        if (cita.factura) {
            // Quien no puede ver facturas (mecánico) solo ve el número: el enlace le respondería "sin permiso".
            acciones.append(this.#permisos.verFacturas
                ? crear('a', { clase: 'boton boton-peque boton-oscuro', texto: cita.factura.numero, atributos: { href: `factura.html?id=${cita.factura.id}` } })
                : crear('span', { clase: 'ayuda', texto: cita.factura.numero }));
        } else if (cita.estado !== 'Pendiente' && cita.estado !== 'Cancelada') {
            if (this.#permisos.facturar) {
                acciones.append(boton('Facturar', 'boton boton-peque boton-oscuro', () => this.#alFacturar(cita)));
            }
            if (this.#permisos.solicitarAbono) {
                acciones.append(boton('Solicitar abono', 'boton boton-peque boton-oscuro', () => this.#alSolicitarAbono(cita)));
            }
        }

        return acciones.childElementCount === 0 ? celda('—') : crear('td', {}, acciones);
    }

    // ───────── Acciones del usuario ─────────

    // Cambia el estado de la cita. Si la API lo rechaza, se vuelve a dibujar la tabla.
    async #guardar(cita, datos) {
        await this.#ejecutar(async () => {
            await this.#api.cambiarEstadoCita(cita.id, datos);
            await this.#cargarCitas();
            this.#mostrarMensaje(`Cita ${cita.codigo} actualizada.`, 'exito');
            await this.#alCambiarCitas();
        });

        this.#pintar();
    }

    // PUT /api/abonos/{id}/recibir o /anular. Tras el cambio se recargan las citas.
    async #accionAbono(cita, abono, accion) {
        await this.#ejecutar(async () => {
            if (accion === 'recibir') {
                await this.#api.recibirAbono(abono.id);
            } else {
                await this.#api.anularAbono(abono.id);
            }
            await this.#cargarCitas();
            this.#mostrarMensaje(accion === 'recibir'
                ? `Abono de ${formatearMoneda(abono.monto)} registrado en la cita ${cita.codigo}.`
                : `Abono de la cita ${cita.codigo} anulado.`, 'exito');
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
