import { ApiGalgo, ErrorApi } from './apiGalgo.js';
import { PRECIOS, SERVICIOS, TIPOS } from './catalogo.js';
import { URL_API } from './config.js';
import { crear } from './dom.js';
import { formatearFecha, formatearMoneda, hoyIso } from './formato.js';
import { MenuSesion } from './menu.js';
import { Sesion } from './sesion.js';
import {
    esPlacaValida, esSoloLetras, esTelefonoValido, MENSAJE_COLOR, MENSAJE_MARCA, MENSAJE_PLACA, MENSAJE_TELEFONO, normalizarTelefono,
    validarNombreYApellido
} from './validaciones.js';

// Página "Solicitar cita": solo para clientes con sesión iniciada.
class PaginaCita {
    #api;
    #sesion;
    #elementos;
    #perfil = null;          // Datos actuales del cliente, tal como los tiene la API
    #consultaDeHoras = 0;    // Evita que una respuesta lenta pise a una más reciente

    constructor(api, sesion) {
        this.#api = api;
        this.#sesion = sesion;
        this.#elementos = {
            mensaje: document.getElementById('mensaje'),
            zona: document.getElementById('zona-formulario'),
            formulario: document.getElementById('form-cita'),
            grupoServicios: document.getElementById('grupo-servicios'),
            fecha: document.getElementById('fecha'),
            hora: document.getElementById('hora'),
            nombre: document.getElementById('nombre'),
            apellido: document.getElementById('apellido'),
            correo: document.getElementById('correo'),
            telefono: document.getElementById('telefono'),
            marca: document.getElementById('marca'),
            marcaOtra: document.getElementById('marca-otra'),
            placa: document.getElementById('placa'),
            color: document.getElementById('color'),
            colorOtro: document.getElementById('color-otro'),
            descripcion: document.getElementById('notas')
        };
    }

    async iniciar() {
        const usuario = this.#sesion.usuario;

        // Solo los clientes con sesión iniciada pueden pedir cita.
        if (!usuario || usuario.rol !== 'cliente') {
            this.#mostrarAvisoSinSesion(usuario);
            return;
        }

        this.#elementos.formulario.hidden = false;
        this.#elementos.fecha.min = hoyIso();   // No se puede pedir cita en el pasado

        for (const radio of this.#elementos.formulario.querySelectorAll('input[name=tipo]')) {
            radio.addEventListener('change', () => this.#dibujarServicios(radio.value));
        }
        this.#elementos.fecha.addEventListener('change', () => this.#cargarHoras());
        this.#mostrarCampoOtro(this.#elementos.marca, this.#elementos.marcaOtra, 'otra');
        this.#mostrarCampoOtro(this.#elementos.color, this.#elementos.colorOtro, 'otro');
        this.#elementos.formulario.addEventListener('submit', (evento) => this.#guardar(evento));

        this.#preseleccionarTipo();

        // Se rellenan los datos del cliente con los de su cuenta.
        await this.#ejecutar(async () => {
            this.#perfil = await this.#api.obtenerPerfil();
            this.#elementos.nombre.value = this.#perfil.nombre;
            this.#elementos.apellido.value = this.#perfil.apellido;
            this.#elementos.correo.value = this.#perfil.correo;
            this.#elementos.telefono.value = this.#perfil.telefono ?? '';
        });
    }

    // ───────── Acciones del usuario ─────────

    async #guardar(evento) {
        evento.preventDefault();   // Evita que el formulario recargue la página

        const datos = this.#leerFormulario();
        const errores = this.#validar(datos);
        if (errores.length > 0) {
            this.#mostrarMensaje(errores.join('\n'), 'error');
            return;
        }

        const botonEnviar = this.#elementos.formulario.querySelector('[type=submit]');
        botonEnviar.disabled = true;   // Evita doble envío

        await this.#ejecutar(async () => {
            await this.#actualizarContactoSiCambio(datos);

            try {
                const cita = await this.#api.solicitarCita({
                    marca: datos.marca,
                    placa: datos.placa,
                    color: datos.color,
                    tipo: datos.tipo,
                    servicios: datos.servicios,
                    fecha: datos.fecha,
                    hora: datos.hora,
                    descripcion: datos.descripcion
                });
                this.#mostrarConfirmacion(cita);
            } catch (error) {
                // 409: alguien más tomó esa hora; se actualiza la lista para que elija otra.
                if (error instanceof ErrorApi && error.estado === 409) {
                    await this.#cargarHoras();
                }
                throw error;
            }
        });

        botonEnviar.disabled = false;
    }

    // Si el cliente corrigió su nombre, apellido o teléfono, se guarda en su cuenta (PUT /api/perfil).
    async #actualizarContactoSiCambio(datos) {
        if (!this.#perfil) {
            throw new Error('No se pudieron cargar tus datos. Recarga la página e intenta de nuevo.');
        }

        const cambio = datos.nombre !== this.#perfil.nombre
            || datos.apellido !== this.#perfil.apellido
            || normalizarTelefono(datos.telefono) !== (this.#perfil.telefono ?? '');

        if (!cambio) {
            return;
        }

        await this.#api.actualizarPerfil({
            nombre: datos.nombre,
            apellido: datos.apellido,
            correo: this.#perfil.correo,
            telefono: datos.telefono
        });

        // La API respondió 204 (sin cuerpo): se actualizan los datos guardados (el teléfono, como lo guarda la API).
        this.#perfil = { ...this.#perfil, nombre: datos.nombre, apellido: datos.apellido, telefono: normalizarTelefono(datos.telefono) };
        this.#sesion.actualizarUsuario(this.#perfil);
    }

    // Pide a la API las horas libres de la fecha elegida.
    async #cargarHoras() {
        const fecha = this.#elementos.fecha.value;
        const consulta = ++this.#consultaDeHoras;

        if (!fecha) {
            this.#llenarHoras([], 'Elige una fecha primero');
            return;
        }

        await this.#ejecutar(async () => {
            const horas = await this.#api.obtenerHorasLibres(fecha);
            if (consulta !== this.#consultaDeHoras) {
                return;   // Mientras tanto eligió otra fecha
            }

            const sinHoras = new Date(`${fecha}T00:00:00`).getDay() === 0
                ? 'El taller no atiende los domingos'
                : 'No quedan horas libres ese día';
            this.#llenarHoras(horas, sinHoras);
        });
    }

    // ───────── Métodos de apoyo ─────────

    // Si se llegó desde "Servicios" con ?tipo=reparacion, ese tipo ya aparece elegido.
    #preseleccionarTipo() {
        const previo = new URLSearchParams(location.search).get('tipo');
        if (!Object.hasOwn(TIPOS, previo ?? '')) {
            return;
        }

        const radio = [...this.#elementos.formulario.querySelectorAll('input[name=tipo]')].find((r) => r.value === previo);
        if (radio) {
            radio.checked = true;
            this.#dibujarServicios(previo);
        }
    }

    #mostrarAvisoSinSesion(usuario) {
        const aviso = crear('div', { clase: 'aviso', atributos: { role: 'status' } });

        if (usuario && usuario.rol !== 'cliente') {
            aviso.append('Las citas las piden los clientes. Revisa las solicitudes desde el ', crear('a', { texto: 'panel', atributos: { href: 'panel.html' } }), '.');
        } else {
            const siguiente = encodeURIComponent('cita.html' + location.search);
            aviso.append(
                'Para solicitar una cita necesitas una cuenta. ',
                crear('a', { texto: 'Inicia sesión', atributos: { href: `login.html?next=${siguiente}` } }),
                ' o ',
                crear('a', { texto: 'crea tu cuenta', atributos: { href: 'registro.html' } }),
                '.'
            );
        }

        this.#elementos.zona.replaceChildren(aviso);
    }

    // Dibuja las casillas de servicios del tipo elegido, cada una con su precio de lista (sin ITBMS).
    #dibujarServicios(tipo) {
        const casillas = SERVICIOS[tipo].map((servicio) =>
            crear('label', { clase: 'opcion' },
                crear('input', { atributos: { type: 'checkbox', name: 'servicio', value: servicio } }),
                crear('span', { texto: servicio }),
                crear('span', { clase: 'precio-servicio', texto: formatearMoneda(PRECIOS[servicio]) })));

        this.#elementos.grupoServicios.replaceChildren(...casillas);
    }

    // Marca y color: al elegir "Otra marca" / "Otro color" aparece un campo para escribirlo.
    #mostrarCampoOtro(lista, campoOtro, valorOtro) {
        lista.addEventListener('change', () => {
            const esOtro = lista.value === valorOtro;
            campoOtro.hidden = !esOtro;
            if (esOtro) {
                campoOtro.focus();
            } else {
                campoOtro.value = '';
            }
        });
    }

    // Lo que se envía a la API: la opción elegida o, si es "Otra/Otro", lo que escribió el cliente.
    #valorElegido(lista, campoOtro, valorOtro) {
        return lista.value === valorOtro ? campoOtro.value.trim() : lista.value;
    }

    #llenarHoras(horas, textoSinHoras) {
        const lista = this.#elementos.hora;

        if (horas.length === 0) {
            lista.replaceChildren(new Option(textoSinHoras, ''));
            return;
        }

        lista.replaceChildren(new Option('Elige una hora', ''), ...horas.map((hora) => new Option(hora, hora)));
    }

    // Arma el objeto que se envía como JSON. Los nombres coinciden con SolicitarCitaDto.
    #leerFormulario() {
        const tipo = this.#elementos.formulario.querySelector('input[name=tipo]:checked');

        return {
            nombre: this.#elementos.nombre.value.trim(),
            apellido: this.#elementos.apellido.value.trim(),
            telefono: this.#elementos.telefono.value.trim(),
            marca: this.#valorElegido(this.#elementos.marca, this.#elementos.marcaOtra, 'otra'),
            placa: this.#elementos.placa.value.trim().toUpperCase(),
            color: this.#valorElegido(this.#elementos.color, this.#elementos.colorOtro, 'otro'),
            tipo: tipo ? tipo.value : '',
            servicios: [...this.#elementos.formulario.querySelectorAll('input[name=servicio]:checked')].map((c) => c.value),
            fecha: this.#elementos.fecha.value,
            hora: this.#elementos.hora.value,
            descripcion: this.#elementos.descripcion.value.trim()
        };
    }

    // Validaciones del navegador (la API repite las mismas y es la que decide).
    #validar(datos) {
        const errores = [];

        validarNombreYApellido(datos, errores);
        if (!esTelefonoValido(datos.telefono)) errores.push(MENSAJE_TELEFONO);
        if (!datos.marca) {
            errores.push('Elige la marca del vehículo (si es "Otra marca", escríbela).');
        } else if (datos.marca.length < 2 || !esSoloLetras(datos.marca)) {
            errores.push(MENSAJE_MARCA + ' Debe tener al menos 2 letras.');
        }
        if (!datos.placa) {
            errores.push('El número de placa es obligatorio.');
        } else if (!esPlacaValida(datos.placa)) {
            errores.push(MENSAJE_PLACA);
        }
        if (!datos.color) {
            errores.push('Elige el color del vehículo (si es "Otro color", escríbelo).');
        } else if (datos.color.length < 2 || !esSoloLetras(datos.color)) {
            errores.push(MENSAJE_COLOR + ' Debe tener al menos 2 letras.');
        }
        if (!datos.tipo) errores.push('Elige el tipo de cita.');

        if (!datos.fecha) {
            errores.push('Elige la fecha de la cita.');
        } else if (datos.fecha < hoyIso()) {
            errores.push('La fecha no puede ser anterior a hoy.');
        } else if (new Date(`${datos.fecha}T00:00:00`).getDay() === 0) {
            errores.push('El taller no atiende los domingos.');
        }

        if (!datos.hora) errores.push('Elige una hora disponible.');
        if (!datos.descripcion) errores.push('Cuéntanos qué le pasa al vehículo.');

        return errores;
    }

    #mostrarConfirmacion(cita) {
        const confirmacion = crear('div', { clase: 'confirmacion', atributos: { role: 'status' } },
            crear('h2', { texto: '¡Solicitud enviada!' }),
            crear('p', { texto: 'Tu código de cita es:' }),
            crear('p', { clase: 'codigo', texto: cita.codigo }),
            crear('p', {},
                'Tu cita quedó ', crear('strong', { texto: 'pendiente de aprobación' }),
                ` para el ${formatearFecha(cita.fecha)} a las ${cita.hora}. Puedes ver cómo avanza en `,
                crear('a', { texto: 'Mis citas', atributos: { href: 'mis-citas.html' } }), '.'));

        this.#elementos.zona.replaceChildren(confirmacion);
        window.scrollTo({ top: 0, behavior: 'smooth' });
    }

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
new PaginaCita(api, sesion).iniciar();
