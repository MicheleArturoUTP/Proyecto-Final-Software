// Clave con la que se guarda la sesión en sessionStorage.
const CLAVE_SESION = 'galgo_sesion';

// Guarda el token y los datos del usuario en sessionStorage (se borran al cerrar la pestaña).
export class Sesion {
    get #datos() {
        try {
            return JSON.parse(sessionStorage.getItem(CLAVE_SESION)) ?? null;
        } catch {
            return null;
        }
    }

    get token() {
        return this.#datos?.token ?? null;
    }

    get usuario() {
        return this.#datos?.usuario ?? null;
    }

    get activa() {
        return this.token !== null;
    }

    // Guarda lo que devuelve la API: { token, usuario }.
    iniciar(respuesta) {
        sessionStorage.setItem(CLAVE_SESION, JSON.stringify({ token: respuesta.token, usuario: respuesta.usuario }));
    }

    // Por ejemplo, cuando el cliente corrige su nombre o teléfono.
    actualizarUsuario(usuario) {
        sessionStorage.setItem(CLAVE_SESION, JSON.stringify({ token: this.token, usuario }));
    }

    cerrar() {
        sessionStorage.removeItem(CLAVE_SESION);
    }

    salir() {
        this.cerrar();
        location.href = 'login.html';
    }

    // Manda al inicio de sesión y recuerda a qué página volver (?next=).
    irALogin() {
        const pagina = location.pathname.split('/').pop() + location.search;
        location.replace('login.html?next=' + encodeURIComponent(pagina));
    }

    // Protege el panel: cualquier usuario del personal (maestro, recepción, mecánico o caja), no los clientes.
    requerirPersonal() {
        const usuario = this.usuario;
        if (!usuario || usuario.rol === 'cliente') {
            this.irALogin();
            return null;
        }
        return usuario;
    }

    // Protege una página: devuelve el usuario si hay sesión (y el rol pedido); si no, va al login y devuelve null.
    requerir(rol = null) {
        const usuario = this.usuario;
        if (!usuario || (rol && usuario.rol !== rol)) {
            this.irALogin();
            return null;
        }
        return usuario;
    }
}
