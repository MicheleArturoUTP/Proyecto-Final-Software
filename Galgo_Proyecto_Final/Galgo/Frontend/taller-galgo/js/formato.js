// Funciones de formato para mostrar datos en pantalla.

// 85.6 -> "B/. 85.60"
export function formatearMoneda(valor) {
    return 'B/. ' + Number(valor || 0).toFixed(2);
}

// "2026-11-25" -> "25/11/2026" sin usar Date (evita el desfase por zona horaria).
export function formatearFecha(fechaIso) {
    return fechaIso ? fechaIso.slice(0, 10).split('-').reverse().join('/') : '';
}

// Fecha de hoy en formato AAAA-MM-DD (el que usan los campos de fecha y la API).
export function hoyIso() {
    const hoy = new Date();
    const mes = String(hoy.getMonth() + 1).padStart(2, '0');
    const dia = String(hoy.getDate()).padStart(2, '0');
    return `${hoy.getFullYear()}-${mes}-${dia}`;
}

// "En reparación" -> "estado-En-reparacion" (clase CSS que da el color al estado).
export function claseEstado(estado) {
    return 'estado-' + String(estado).normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/\s+/g, '-');
}

export function nombreCompleto(persona) {
    return persona ? `${persona.nombre} ${persona.apellido}`.trim() : '(cliente eliminado)';
}
