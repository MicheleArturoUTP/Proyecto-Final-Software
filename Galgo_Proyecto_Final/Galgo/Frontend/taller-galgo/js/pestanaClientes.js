import { boton, celda, crear, filaVacia } from './dom.js';
import { nombreCompleto } from './formato.js';

// Pestaña "Clientes" del panel: lista los clientes y permite editarlos (diálogo) o eliminarlos.
export class PestanaClientes {
    #api;
    #elementos;
    #clientes = [];
    #alEditar;      // Avisa al panel que se pulsó "Editar" en un cliente (abre el diálogo)
    #alEliminar;    // Avisa al panel que se eliminó un cliente (también se borraron sus citas y facturas)
    #puedeEliminar; // Solo el maestro elimina clientes

    constructor(api, { alEditar, alEliminar, puedeEliminar }) {
        this.#api = api;
        this.#puedeEliminar = puedeEliminar;
        this.#alEditar = alEditar;
        this.#alEliminar = alEliminar;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-clientes'),
            cuerpoTabla: document.getElementById('tabla-clientes')
        };
    }

    async iniciar() {
        await this.recargar();
    }

    // El panel lo llama cuando se guarda un cliente en el diálogo. mensajeExito es opcional.
    async recargar(mensajeExito = null) {
        await this.#ejecutar(async () => {
            await this.#cargarClientes();
            if (mensajeExito) {
                this.#mostrarMensaje(mensajeExito, 'exito');
            }
        });
    }

    // ───────── Carga de datos ─────────

    async #cargarClientes() {
        this.#clientes = await this.#api.obtenerClientes();
        const cuerpo = this.#elementos.cuerpoTabla;

        cuerpo.replaceChildren();

        if (this.#clientes.length === 0) {
            cuerpo.append(filaVacia(5, 'Todavía no hay clientes registrados.'));
            return;
        }

        for (const cliente of this.#clientes) {
            cuerpo.append(this.#crearFila(cliente));
        }
    }

    #crearFila(cliente) {
        return crear('tr', {},
            celda(nombreCompleto(cliente)),
            celda(cliente.correo),
            celda(cliente.telefono ?? ''),
            celda(String(cliente.totalCitas)),
            crear('td', {}, crear('div', { clase: 'fila-acciones' },
                boton('Editar', 'boton boton-peque boton-oscuro', () => this.#alEditar(cliente)),
                ...(this.#puedeEliminar ? [boton('Eliminar', 'boton boton-peque boton-oscuro', () => this.#eliminar(cliente))] : []))));
    }

    // ───────── Acciones del usuario ─────────

    async #eliminar(cliente) {
        const aviso = `¿Eliminar a ${nombreCompleto(cliente)}? Se borrarán también sus citas y sus facturas. Esta acción no se puede deshacer.`;
        if (!confirm(aviso)) {
            return;
        }

        await this.#ejecutar(async () => {
            await this.#api.eliminarCliente(cliente.id);
            await this.#cargarClientes();
            this.#mostrarMensaje('Cliente eliminado.', 'exito');
            await this.#alEliminar();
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
