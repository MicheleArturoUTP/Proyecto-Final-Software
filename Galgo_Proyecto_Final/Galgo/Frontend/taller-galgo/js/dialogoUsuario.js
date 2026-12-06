import { ACTIVIDADES, PERMISOS, ROLES, ROLES_ASIGNABLES } from './catalogo.js';
import { esCorreoValido, esTelefonoValido, MENSAJE_TELEFONO, validarNombreYApellido } from './validaciones.js';

// Ventana para crear o editar un usuario del personal y elegir su rol.
export class DialogoUsuario {
    #api;
    #elementos;
    #idEnEdicion = null;   // null = usuario nuevo
    #alGuardar;            // Avisa al panel que se guardó el usuario, para recargar la tabla

    constructor(api, { alGuardar }) {
        this.#api = api;
        this.#alGuardar = alGuardar;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-usuario'),
            dialogo: document.getElementById('dlg-usuario'),
            formulario: document.getElementById('form-usuario'),
            titulo: document.getElementById('usu-titulo'),
            botonCancelar: document.getElementById('usu-cancelar'),
            nombre: document.getElementById('usu-nombre'),
            apellido: document.getElementById('usu-apellido'),
            correo: document.getElementById('usu-correo'),
            telefono: document.getElementById('usu-telefono'),
            rol: document.getElementById('usu-rol'),
            clave: document.getElementById('usu-clave'),
            etiquetaClave: document.getElementById('usu-clave-etiqueta'),
            actividades: document.getElementById('usu-actividades')
        };
    }

    iniciar() {
        this.#elementos.rol.replaceChildren(...ROLES_ASIGNABLES.map((rol) => new Option(ROLES[rol], rol)));
        this.#elementos.rol.addEventListener('change', () => this.#mostrarActividades());
        this.#elementos.formulario.addEventListener('submit', (evento) => this.#guardar(evento));
        this.#elementos.botonCancelar.addEventListener('click', () => this.#elementos.dialogo.close());
    }

    // El panel lo llama con un usuario para editarlo o sin argumentos para crear uno nuevo.
    abrir(usuario = null) {
        this.#idEnEdicion = usuario?.id ?? null;
        this.#ocultarMensaje();
        this.#elementos.formulario.reset();

        this.#elementos.titulo.textContent = usuario ? 'Editar usuario' : 'Nuevo usuario';
        this.#elementos.etiquetaClave.textContent = usuario ? 'Nueva contraseña (opcional)' : 'Contraseña';

        if (usuario) {
            this.#elementos.nombre.value = usuario.nombre;
            this.#elementos.apellido.value = usuario.apellido;
            this.#elementos.correo.value = usuario.correo;
            this.#elementos.telefono.value = usuario.telefono ?? '';
            this.#elementos.rol.value = usuario.rol;
        }

        this.#mostrarActividades();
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
            if (this.#idEnEdicion === null) {
                await this.#api.crearUsuario(datos);
            } else {
                await this.#api.actualizarUsuario(this.#idEnEdicion, datos);
            }
            this.#elementos.dialogo.close();
            await this.#alGuardar(this.#idEnEdicion === null ? 'Usuario creado.' : 'Usuario actualizado.');
        });
    }

    // ───────── Métodos de apoyo ─────────

    // Los nombres coinciden con CrearUsuarioDto y GuardarUsuarioDto.
    #leerFormulario() {
        return {
            nombre: this.#elementos.nombre.value.trim(),
            apellido: this.#elementos.apellido.value.trim(),
            correo: this.#elementos.correo.value.trim(),
            telefono: this.#elementos.telefono.value.trim(),
            rol: this.#elementos.rol.value,
            clave: this.#elementos.clave.value
        };
    }

    #validar(datos) {
        const errores = [];

        validarNombreYApellido(datos, errores);
        if (!esCorreoValido(datos.correo)) errores.push('Escribe un correo válido.');
        if (!esTelefonoValido(datos.telefono)) errores.push(MENSAJE_TELEFONO);
        // Al crear la contraseña es obligatoria; al editar solo si se quiere cambiar.
        if ((this.#idEnEdicion === null || datos.clave) && datos.clave.length < 8) {
            errores.push('La contraseña debe tener al menos 8 caracteres.');
        }

        return errores;
    }

    #mostrarActividades() {
        const lista = (PERMISOS[this.#elementos.rol.value] ?? []).map((permiso) => ACTIVIDADES[permiso]);
        this.#elementos.actividades.textContent = `Actividades de este rol: ${lista.join('; ')}.`;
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
