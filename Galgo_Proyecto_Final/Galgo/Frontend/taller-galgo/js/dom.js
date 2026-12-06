// Ayudas para crear elementos HTML de forma segura (el texto siempre va como texto, nunca como HTML).

// crear('td', { clase: 'numero', texto: 'B/. 5.00' }, hijo1, 'texto suelto', hijo2)
export function crear(etiqueta, opciones = {}, ...hijos) {
    const elemento = document.createElement(etiqueta);
    const { clase, texto, atributos = {}, alHacerClic } = opciones;

    if (clase) {
        elemento.className = clase;
    }
    if (texto !== undefined) {
        elemento.textContent = texto;
    }
    for (const [nombre, valor] of Object.entries(atributos)) {
        elemento.setAttribute(nombre, valor);
    }
    if (alHacerClic) {
        elemento.addEventListener('click', alHacerClic);
    }

    elemento.append(...hijos);   // Los textos sueltos se agregan como texto, nunca como HTML
    return elemento;
}

export const celda = (texto, clase = '') => crear('td', { clase, texto });

export const saltoDeLinea = () => document.createElement('br');

export function boton(texto, clase, alHacerClic) {
    return crear('button', { clase, texto, atributos: { type: 'button' }, alHacerClic });
}

// Fila de una tabla con un solo mensaje ("No hay citas...").
export function filaVacia(columnas, texto) {
    const celdaUnica = crear('td', { clase: 'vacio', texto });
    celdaUnica.colSpan = columnas;
    return crear('tr', {}, celdaUnica);
}

// Descarga un archivo (Blob) que llegó de la API.
export function descargarArchivo(blob, nombre) {
    const enlace = crear('a', { atributos: { href: URL.createObjectURL(blob), download: nombre } });
    document.body.append(enlace);
    enlace.click();
    enlace.remove();
    setTimeout(() => URL.revokeObjectURL(enlace.href), 1000);
}
