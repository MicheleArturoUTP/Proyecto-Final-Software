import { ROLES } from './catalogo.js';
import { boton, celda, crear, filaVacia } from './dom.js';
import { nombreCompleto } from './formato.js';

// Pestaña "Usuarios" del panel (solo el maestro): lista al personal y permite crearlo, editarlo o eliminarlo.
export class PestanaUsuarios {
    #api;
    #elementos;
    #alEditar;   // Avisa al panel que se pulsó "Editar" (o "Nuevo usuario" con null) para abrir el diálogo

    constructor(api, { alEditar }) {
        this.#api = api;
        this.#alEditar = alEditar;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-usuarios'),
            cuerpoTabla: document.getElementById('tabla-usuarios'),
            botonNuevo: document.getElementById('usu-nuevo')
        };
    }

    async iniciar() {
        this.#elementos.botonNuevo.addEventListener('click', () => this.#alEditar(null));
        await this.recargar();
    }

    // El panel lo llama cuando se guarda un usuario en el diálogo. mensajeExito es opcional.
    async recargar(mensajeExito = null) {
        await this.#ejecutar(async () => {
            await this.#cargarUsuarios();
            if (mensajeExito) {
                this.#mostrarMensaje(mensajeExito, 'exito');
            }
        });
    }

    // ───────── Carga de datos ─────────

    async #cargarUsuarios() {
        const usuarios = await this.#api.obtenerUsuarios();
        const cuerpo = this.#elementos.cuerpoTabla;

        cuerpo.replaceChildren();

        if (usuarios.length === 0) {
            cuerpo.append(filaVacia(5, 'Todavía no hay usuarios.'));
            return;
        }

        for (const usuario of usuarios) {
            cuerpo.append(this.#crearFila(usuario));
        }
    }

    #crearFila(usuario) {
        // El maestro se muestra pero no se edita ni se elimina desde aquí.
        const esMaestro = usuario.rol === 'admin';
        const acciones = esMaestro
            ? celda('—')
            : crear('td', {}, crear('div', { clase: 'fila-acciones' },
                boton('Editar', 'boton boton-peque boton-oscuro', () => this.#alEditar(usuario)),
                boton('Eliminar', 'boton boton-peque boton-oscuro', () => this.#eliminar(usuario))));

        return crear('tr', {},
            celda(nombreCompleto(usuario)),
            celda(usuario.correo),
            celda(usuario.telefono ?? ''),
            crear('td', {}, crear('span', { clase: 'badge', texto: ROLES[usuario.rol] ?? usuario.rol })),
            acciones);
    }

    // ───────── Acciones del usuario ─────────

    async #eliminar(usuario) {
        if (!confirm(`¿Eliminar a ${nombreCompleto(usuario)}? Ya no podrá entrar al sistema. Esta acción no se puede deshacer.`)) {
            return;
        }

        await this.#ejecutar(async () => {
            await this.#api.eliminarUsuario(usuario.id);
            await this.#cargarUsuarios();
            this.#mostrarMensaje('Usuario eliminado.', 'exito');
        });
    }

    // ───────── Métodos de apoyo ─────────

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
