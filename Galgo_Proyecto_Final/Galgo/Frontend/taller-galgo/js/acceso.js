import { ApiGalgo } from './apiGalgo.js';
import { URL_API } from './config.js';
import { MenuSesion } from './menu.js';
import { Sesion } from './sesion.js';
import { esCorreoValido, esTelefonoValido, MENSAJE_TELEFONO, validarNombreYApellido } from './validaciones.js';

// Decide a qué página ir después de entrar (?next= o la que le toca a su rol). Solo páginas del sitio.
function destinoTrasEntrar(usuario) {
    const siguiente = new URLSearchParams(location.search).get('next');
    if (siguiente && /^[a-z0-9-]+\.html(\?[a-z0-9=&_-]*)?$/i.test(siguiente)) {
        return siguiente;
    }
    return usuario.rol !== 'cliente' ? 'panel.html' : 'mis-citas.html';
}

// ───────── Página de inicio de sesión ─────────

class PaginaLogin {
    #api;
    #sesion;
    #elementos;

    constructor(api, sesion) {
        this.#api = api;
        this.#sesion = sesion;
        this.#elementos = {
            mensaje: document.getElementById('mensaje'),
            formulario: document.getElementById('form-login'),
            correo: document.getElementById('correo'),
            clave: document.getElementById('clave')
        };
    }

    iniciar() {
        this.#elementos.formulario.addEventListener('submit', (evento) => this.#entrar(evento));
    }

    async #entrar(evento) {
        evento.preventDefault();   // Evita que el formulario recargue la página

        const correo = this.#elementos.correo.value.trim();
        const clave = this.#elementos.clave.value;

        if (!correo || !clave) {
            this.#mostrarMensaje('Escribe tu correo y tu contraseña.', 'error');
            return;
        }

        const botonEnviar = this.#elementos.formulario.querySelector('[type=submit]');
        botonEnviar.disabled = true;   // Evita doble envío

        await this.#ejecutar(async () => {
            const respuesta = await this.#api.iniciarSesion({ correo, clave });
            this.#sesion.iniciar(respuesta);
            location.href = destinoTrasEntrar(respuesta.usuario);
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

// ───────── Página de registro ─────────

class PaginaRegistro {
    #api;
    #sesion;
    #elementos;

    constructor(api, sesion) {
        this.#api = api;
        this.#sesion = sesion;
        this.#elementos = {
            mensaje: document.getElementById('mensaje'),
            formulario: document.getElementById('form-registro'),
            nombre: document.getElementById('nombre'),
            apellido: document.getElementById('apellido'),
            correo: document.getElementById('correo'),
            telefono: document.getElementById('telefono'),
            clave: document.getElementById('clave'),
            claveRepetida: document.getElementById('clave2')
        };
    }

    iniciar() {
        this.#elementos.formulario.addEventListener('submit', (evento) => this.#registrar(evento));
    }

    async #registrar(evento) {
        evento.preventDefault();

        const datos = this.#leerFormulario();
        const errores = this.#validar(datos);
        if (errores.length > 0) {
            this.#mostrarMensaje(errores.join('\n'), 'error');
            return;
        }

        const botonEnviar = this.#elementos.formulario.querySelector('[type=submit]');
        botonEnviar.disabled = true;

        await this.#ejecutar(async () => {
            const respuesta = await this.#api.registrar(datos);
            this.#sesion.iniciar(respuesta);   // Tras registrarse queda con la sesión iniciada
            location.href = destinoTrasEntrar(respuesta.usuario);
        });

        botonEnviar.disabled = false;
    }

    // ───────── Métodos de apoyo ─────────

    // Arma el objeto que se envía como JSON. Los nombres coinciden con RegistroDto.
    #leerFormulario() {
        return {
            nombre: this.#elementos.nombre.value.trim(),
            apellido: this.#elementos.apellido.value.trim(),
            correo: this.#elementos.correo.value.trim(),
            telefono: this.#elementos.telefono.value.trim(),
            clave: this.#elementos.clave.value
        };
    }

    // Validaciones del navegador (la API repite las mismas y es la que decide).
    #validar(datos) {
        const errores = [];

        validarNombreYApellido(datos, errores);
        if (!esCorreoValido(datos.correo)) errores.push('Escribe un correo válido.');
        if (!esTelefonoValido(datos.telefono)) errores.push(MENSAJE_TELEFONO);
        if (datos.clave.length < 8) errores.push('La contraseña debe tener al menos 8 caracteres.');
        if (datos.clave !== this.#elementos.claveRepetida.value) errores.push('Las dos contraseñas no coinciden.');

        return errores;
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
        mensaje.scrollIntoView?.({ behavior: 'smooth', block: 'nearest' });
    }

    #ocultarMensaje() {
        this.#elementos.mensaje.hidden = true;
    }
}

// ───────── Punto de entrada ─────────

const sesion = new Sesion();
const api = new ApiGalgo(URL_API, sesion);
new MenuSesion(sesion).pintar();

if (document.getElementById('form-login')) {
    new PaginaLogin(api, sesion).iniciar();
}
if (document.getElementById('form-registro')) {
    new PaginaRegistro(api, sesion).iniciar();
}
