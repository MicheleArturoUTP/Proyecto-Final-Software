import { boton, crear } from './dom.js';

// Agrega al menú los enlaces según quién entró: "Iniciar sesión", o "Mis citas" / "Panel" más el botón "Salir".
export class MenuSesion {
    #sesion;

    constructor(sesion) {
        this.#sesion = sesion;
    }

    pintar() {
        const menu = document.querySelector('.menu');
        if (!menu) {
            return;
        }

        const usuario = this.#sesion.usuario;

        if (!usuario) {
            menu.append(this.#crearEnlace('login.html', 'Iniciar sesión'));
            return;
        }

        if (usuario.rol !== 'cliente') {   // Maestro y personal entran al panel
            menu.append(this.#crearEnlace('panel.html', 'Panel'));
        } else {
            menu.append(this.#crearEnlace('mis-citas.html', 'Mis citas'));
        }

        menu.append(boton(`Salir (${usuario.nombre})`, 'menu-salir', () => this.#sesion.salir()));
    }

    #crearEnlace(destino, texto) {
        const pagina = location.pathname.split('/').pop().toLowerCase();
        const enlace = crear('a', { texto, atributos: { href: destino } });
        if (pagina === destino) {
            enlace.setAttribute('aria-current', 'page');
        }
        return enlace;
    }
}
