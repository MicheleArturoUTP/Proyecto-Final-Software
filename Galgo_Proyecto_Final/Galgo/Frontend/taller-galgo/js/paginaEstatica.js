import { MenuSesion } from './menu.js';
import { Sesion } from './sesion.js';

// Páginas sin lógica propia (inicio, servicios, trabajos, contacto): solo dibujan el menú según la sesión.
new MenuSesion(new Sesion()).pintar();
