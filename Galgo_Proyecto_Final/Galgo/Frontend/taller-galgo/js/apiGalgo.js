// Error propio para las respuestas fallidas de la API.
export class ErrorApi extends Error {
    constructor(mensaje, estado) {
        super(mensaje);
        this.name = 'ErrorApi';
        this.estado = estado;   // Código HTTP (0 si no hubo conexión)
    }
}

// Encapsula todas las llamadas a la API de Servicios Galgo.
export class ApiGalgo {
    #urlBase;
    #sesion;

    // sesion: la clase Sesion, de donde sale el token JWT que se envía en cada petición.
    constructor(urlBase, sesion) {
        this.#urlBase = urlBase;
        this.#sesion = sesion;
    }

    // ───────── Métodos públicos: uno por endpoint ─────────

    // Cuentas y sesión

    registrar(datos) {
        return this.#solicitar('/api/auth/registro', 'POST', datos);
    }

    iniciarSesion(datos) {
        return this.#solicitar('/api/auth/login', 'POST', datos);
    }

    obtenerPerfil() {
        return this.#solicitar('/api/perfil');
    }

    actualizarPerfil(datos) {
        return this.#solicitar('/api/perfil', 'PUT', datos);
    }

    // Citas

    obtenerHorasLibres(fecha) {
        return this.#solicitar(`/api/citas/horas?fecha=${encodeURIComponent(fecha)}`);
    }

    obtenerCitas(estado = '') {
        const filtro = estado ? `?estado=${encodeURIComponent(estado)}` : '';
        return this.#solicitar('/api/citas' + filtro);
    }

    obtenerMisCitas() {
        return this.#solicitar('/api/citas/mias');
    }

    obtenerCita(id) {
        return this.#solicitar(`/api/citas/${id}`);
    }

    solicitarCita(datos) {
        return this.#solicitar('/api/citas', 'POST', datos);
    }

    cambiarEstadoCita(id, datos) {
        return this.#solicitar(`/api/citas/${id}/estado`, 'PUT', datos);
    }

    // Clientes (personal autorizado)

    obtenerClientes() {
        return this.#solicitar('/api/clientes');
    }

    obtenerCliente(id) {
        return this.#solicitar(`/api/clientes/${id}`);
    }

    actualizarCliente(id, datos) {
        return this.#solicitar(`/api/clientes/${id}`, 'PUT', datos);
    }

    eliminarCliente(id) {
        return this.#solicitar(`/api/clientes/${id}`, 'DELETE');
    }

    // Usuarios del personal (solo el maestro)

    obtenerUsuarios() {
        return this.#solicitar('/api/usuarios');
    }

    crearUsuario(datos) {
        return this.#solicitar('/api/usuarios', 'POST', datos);
    }

    actualizarUsuario(id, datos) {
        return this.#solicitar(`/api/usuarios/${id}`, 'PUT', datos);
    }

    eliminarUsuario(id) {
        return this.#solicitar(`/api/usuarios/${id}`, 'DELETE');
    }

    // Abonos (solicitud de abono para comprar una refacción o insumo)

    solicitarAbono(datos) {
        return this.#solicitar('/api/abonos', 'POST', datos);
    }

    recibirAbono(id) {
        return this.#solicitar(`/api/abonos/${id}/recibir`, 'PUT');
    }

    anularAbono(id) {
        return this.#solicitar(`/api/abonos/${id}/anular`, 'PUT');
    }

    // Facturas

    obtenerFacturas() {
        return this.#solicitar('/api/facturas');
    }

    obtenerMisFacturas() {
        return this.#solicitar('/api/facturas/mias');
    }

    obtenerFactura(id) {
        return this.#solicitar(`/api/facturas/${id}`);
    }

    crearFactura(datos) {
        return this.#solicitar('/api/facturas', 'POST', datos);
    }

    solicitarEnvioFactura(id) {
        return this.#solicitar(`/api/facturas/${id}/solicitar-envio`, 'POST');
    }

    enviarFactura(id) {
        return this.#solicitar(`/api/facturas/${id}/enviar`, 'POST');
    }

    // Reportes (devuelven un Blob con el CSV)

    descargarReporteDiario(fecha) {
        return this.#solicitar(`/api/reportes/diario?fecha=${encodeURIComponent(fecha)}`, 'GET', null, true);
    }

    descargarReporteMensual(mes) {
        return this.#solicitar(`/api/reportes/mensual?mes=${encodeURIComponent(mes)}`, 'GET', null, true);
    }

    // Resumen que se ve en pantalla (citas, completadas, facturado). Lo calcula la API con la misma regla que el CSV.
    obtenerResumenDiario(fecha) {
        return this.#solicitar(`/api/reportes/resumen/diario?fecha=${encodeURIComponent(fecha)}`);
    }

    obtenerResumenMensual(mes) {
        return this.#solicitar(`/api/reportes/resumen/mensual?mes=${encodeURIComponent(mes)}`);
    }

    // ───────── Métodos privados de apoyo ─────────

    // Hace la petición HTTP y devuelve el JSON de la respuesta (o el Blob, si comoArchivo es true).
    async #solicitar(ruta, metodo = 'GET', cuerpo = null, comoArchivo = false) {
        const opciones = {
            method: metodo,
            headers: { Accept: comoArchivo ? 'text/csv' : 'application/json' }
        };

        // El token se envía en todas las rutas menos en las de inicio de sesión y registro.
        const token = ruta.startsWith('/api/auth/') ? null : this.#sesion.token;
        if (token) {
            opciones.headers.Authorization = `Bearer ${token}`;
        }

        if (cuerpo !== null) {
            opciones.headers['Content-Type'] = 'application/json';
            opciones.body = JSON.stringify(cuerpo);
        }

        let respuesta;
        try {
            respuesta = await fetch(this.#urlBase + ruta, opciones);
        } catch {
            // fetch solo falla aquí si no hubo respuesta: API apagada, puerto incorrecto o CORS.
            throw new ErrorApi('No se pudo conectar con la API. Verifique que esté en ejecución.', 0);
        }

        if (respuesta.ok && comoArchivo) {
            return await respuesta.blob();
        }

        // 204 No Content: la operación funcionó y no hay cuerpo que leer.
        if (respuesta.status === 204) {
            return null;
        }

        const contenido = await this.#leerJson(respuesta);

        if (!respuesta.ok) {
            // 401 con token enviado: la sesión venció o la cuenta ya no existe. Se cierra y se vuelve al login.
            if (respuesta.status === 401 && token) {
                this.#sesion.cerrar();
                this.#sesion.irALogin();
            }
            throw new ErrorApi(this.#construirMensajeError(respuesta.status, contenido), respuesta.status);
        }

        return contenido;
    }

    async #leerJson(respuesta) {
        const texto = await respuesta.text();
        if (!texto) {
            return null;
        }

        try {
            return JSON.parse(texto);
        } catch {
            return null;   // La respuesta no era JSON
        }
    }

    // Convierte el ProblemDetails de la API en un mensaje para el usuario.
    #construirMensajeError(estado, problema) {
        // 400 de validación: los errores vienen agrupados por campo (uno por línea).
        if (problema?.errors) {
            return Object.values(problema.errors).flat().join('\n');
        }

        if (estado === 403) {
            return 'No tiene permiso para realizar esta acción.';
        }

        if (estado === 404) {
            return 'El registro solicitado no existe.';
        }

        if (estado === 429) {
            return 'Demasiados intentos en poco tiempo. Espere un minuto e intente de nuevo.';
        }

        // 503 lleva un mensaje pensado para el usuario (por ejemplo, "el correo no está configurado").
        if (estado >= 500 && estado !== 503) {
            return 'Ocurrió un error en el servidor. Intente de nuevo más tarde.';
        }

        return problema?.detail ?? problema?.title ?? `Error ${estado}.`;
    }
}
