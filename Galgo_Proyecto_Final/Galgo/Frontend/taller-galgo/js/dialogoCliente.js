import { esCorreoValido, esTelefonoValido, MENSAJE_TELEFONO, validarNombreYApellido } from './validaciones.js';

// Ventana emergente para editar los datos de un cliente (PUT /api/clientes/{id}).
export class DialogoCliente {
    #api;
    #elementos;
    #idEnEdicion = null;
    #alGuardar;   // Avisa al panel que se guardó el cliente, para recargar la tabla

    constructor(api, { alGuardar }) {
        this.#api = api;
        this.#alGuardar = alGuardar;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-cliente'),
            dialogo: document.getElementById('dlg-cliente'),
            formulario: document.getElementById('form-cliente'),
            botonCancelar: document.getElementById('cli-cancelar'),
            nombre: document.getElementById('cli-nombre'),
            apellido: document.getElementById('cli-apellido'),
            correo: document.getElementById('cli-correo'),
            telefono: document.getElementById('cli-telefono')
        };
    }

    iniciar() {
        this.#elementos.formulario.addEventListener('submit', (evento) => this.#guardar(evento));
        this.#elementos.botonCancelar.addEventListener('click', () => this.#elementos.dialogo.close());
    }

    // El panel lo llama al pulsar "Editar" en la tabla de clientes.
    abrir(cliente) {
        this.#idEnEdicion = cliente.id;
        this.#ocultarMensaje();
        this.#elementos.nombre.value = cliente.nombre;
        this.#elementos.apellido.value = cliente.apellido;
        this.#elementos.correo.value = cliente.correo;
        this.#elementos.telefono.value = cliente.telefono ?? '';
        this.#elementos.dialogo.showModal();
    }

    // ───────── Acciones del usuario ─────────

    async #guardar(evento) {
        evento.preventDefault();   // Evita que el formulario cierre el diálogo o recargue la página

        const datos = this.#leerFormulario();
        const errores = this.#validar(datos);
        if (errores.length > 0) {
            this.#mostrarMensaje(errores.join('\n'), 'error');
            return;
        }

        await this.#ejecutar(async () => {
            await this.#api.actualizarCliente(this.#idEnEdicion, datos);   // 409 si el correo es de otra cuenta
            this.#elementos.dialogo.close();
            await this.#alGuardar();
        });
    }

    // ───────── Métodos de apoyo ─────────

    // Arma el objeto que se envía como JSON. Los nombres coinciden con GuardarClienteDto.
    #leerFormulario() {
        return {
            nombre: this.#elementos.nombre.value.trim(),
            apellido: this.#elementos.apellido.value.trim(),
            correo: this.#elementos.correo.value.trim(),
            telefono: this.#elementos.telefono.value.trim()
        };
    }

    #validar(datos) {
        const errores = [];

        validarNombreYApellido(datos, errores);
        if (!esCorreoValido(datos.correo)) errores.push('Escribe un correo válido.');
        if (!esTelefonoValido(datos.telefono)) errores.push(MENSAJE_TELEFONO);

        return errores;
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
