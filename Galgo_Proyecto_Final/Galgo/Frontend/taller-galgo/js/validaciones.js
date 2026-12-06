// Validaciones de los formularios. Avisan rápido al usuario; la API vuelve a validar todo.
const PATRON_CORREO = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
// Teléfono de Panamá: exactamente 8 dígitos, con +507 opcional al inicio; se permiten espacios, guiones y paréntesis.
const PATRON_TELEFONO = /^(?=.{8,20}$)(?:\+[\s\-()]*5[\s\-()]*0[\s\-()]*7(?=(?:\D*\d){8}\D*$)|(?=(?:\D*\d){8}\D*$))[0-9\-\s()]+$/;
// 2 a 12 caracteres: letras sin tilde, números, guiones o espacios; empieza y termina con letra o número.
const PATRON_PLACA = /^[A-Za-z0-9][A-Za-z0-9\- ]{0,10}[A-Za-z0-9]$/;
// Nombres, apellidos, marca y color: solo letras (con tildes y ñ), espacios, guiones o apóstrofos.
const PATRON_SOLO_LETRAS = /^\p{L}(?:[\p{L}'\- ]*\p{L})?$/u;

export const esCorreoValido = (correo) => PATRON_CORREO.test(correo.trim());
export const esTelefonoValido = (telefono) => PATRON_TELEFONO.test(telefono.trim());
export const esPlacaValida = (placa) => PATRON_PLACA.test(placa.trim());
export const esSoloLetras = (texto) => PATRON_SOLO_LETRAS.test(texto.trim());

export const MENSAJE_TELEFONO = 'El teléfono debe tener exactamente 8 dígitos, sin contar el +507 opcional ni los espacios o guiones (por ejemplo 6123-4567 o +507 6123 4567).';
export const MENSAJE_PLACA = 'La placa debe tener entre 2 y 12 caracteres (letras sin tilde, números, guiones o espacios).';
export const MENSAJE_NOMBRE = 'El nombre solo puede tener letras (y espacios, guiones o apóstrofos entre ellas).';
export const MENSAJE_APELLIDO = 'El apellido solo puede tener letras (y espacios, guiones o apóstrofos entre ellas).';
export const MENSAJE_MARCA = 'La marca solo puede tener letras (y espacios o guiones entre ellas), sin números.';
export const MENSAJE_COLOR = 'El color solo puede tener letras (y espacios o guiones entre ellas), sin números.';

// Nombre y apellido: obligatorios, mínimo 2 caracteres y solo con letras. Lo usan registro, cita, clientes y usuarios.
export function validarNombreYApellido(datos, errores) {
    if (!datos.nombre) {
        errores.push('El nombre es obligatorio.');
    } else if (datos.nombre.length < 2) {
        errores.push('El nombre debe tener al menos 2 caracteres.');
    } else if (!esSoloLetras(datos.nombre)) {
        errores.push(MENSAJE_NOMBRE);
    }
    if (!datos.apellido) {
        errores.push('El apellido es obligatorio.');
    } else if (datos.apellido.length < 2) {
        errores.push('El apellido debe tener al menos 2 caracteres.');
    } else if (!esSoloLetras(datos.apellido)) {
        errores.push(MENSAJE_APELLIDO);
    }
}

// Deja el teléfono solo con sus 8 dígitos (sin el "+507", espacios ni guiones) para poder compararlo, igual que la API.
export const normalizarTelefono = (telefono) => {
    const limpio = telefono.trim();
    const digitos = limpio.replace(/\D/g, '');
    return limpio.startsWith('+') && digitos.startsWith('507') ? digitos.slice(3) : digitos;
};
