import { descargarArchivo } from './dom.js';
import { formatearMoneda } from './formato.js';

// Pestaña "Reportes": muestra el resumen del período y descarga el CSV.
export class PestanaReportes {
    #api;
    #elementos;
    #consulta = 0;   // Evita que una respuesta lenta pise a una más reciente

    constructor(api) {
        this.#api = api;
        this.#elementos = {
            mensaje: document.getElementById('mensaje-reportes'),
            dia: document.getElementById('rep-dia'),
            mes: document.getElementById('rep-mes'),
            resumenDia: document.getElementById('res-dia'),
            resumenMes: document.getElementById('res-mes'),
            botonCsvDia: document.getElementById('csv-dia'),
            botonCsvMes: document.getElementById('csv-mes')
        };
    }

    iniciar() {
        this.#elementos.dia.addEventListener('change', () => this.pintarResumenes());
        this.#elementos.mes.addEventListener('change', () => this.pintarResumenes());
        this.#elementos.botonCsvDia.addEventListener('click', () => this.#descargar('diario'));
        this.#elementos.botonCsvMes.addEventListener('click', () => this.#descargar('mensual'));
    }

    // El panel lo llama cada vez que cambian las citas o las facturas (y cuando se elige otro día o mes).
    async pintarResumenes() {
        const consulta = ++this.#consulta;
        const dia = this.#elementos.dia.value;
        const mes = this.#elementos.mes.value;

        try {
            const [resumenDia, resumenMes] = await Promise.all([
                dia ? this.#api.obtenerResumenDiario(dia) : null,
                mes ? this.#api.obtenerResumenMensual(mes) : null
            ]);
            if (consulta !== this.#consulta) {
                return;   // Mientras tanto eligió otra fecha
            }

            this.#elementos.resumenDia.textContent = this.#aTexto(resumenDia);
            this.#elementos.resumenMes.textContent = this.#aTexto(resumenMes);
            this.#ocultarMensaje();
        } catch (error) {
            this.#mostrarMensaje(error.message, 'error');
        }
    }

    // ───────── Acciones del usuario ─────────

    async #descargar(tipo) {
        const valor = tipo === 'diario' ? this.#elementos.dia.value : this.#elementos.mes.value;
        if (!valor) {
            this.#ocultarMensaje();
            this.#mostrarMensaje(tipo === 'diario' ? 'Elige primero el día del reporte.' : 'Elige primero el mes del reporte.', 'error');
            return;
        }

        await this.#ejecutar(async () => {
            const archivo = tipo === 'diario'
                ? await this.#api.descargarReporteDiario(valor)
                : await this.#api.descargarReporteMensual(valor);
            descargarArchivo(archivo, `reporte-${tipo}-${valor}.csv`);
        });
    }

    // ───────── Métodos de apoyo ─────────

    #aTexto(resumen) {
        return resumen
            ? `${resumen.totalCitas} citas · ${resumen.completadas} completadas · facturado ${formatearMoneda(resumen.totalFacturado)}`
            : '';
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
    }

    #ocultarMensaje() {
        this.#elementos.mensaje.hidden = true;
    }
}
