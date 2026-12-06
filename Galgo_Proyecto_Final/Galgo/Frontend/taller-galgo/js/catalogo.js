// Catálogos fijos del sitio: estados de cita, servicios, precios y permisos por rol.

// Estados por los que pasa una cita.
export const ESTADOS = ['Pendiente', 'Confirmada', 'En revisión', 'En reparación', 'Esperando refacción', 'Completada', 'Cancelada'];

// Tipos de cita: clave interna (se guarda) -> texto que ve el usuario.
export const TIPOS = { revision: 'Revisión', reparacion: 'Reparación', adicionales: 'Servicios adicionales' };

// Servicios por tipo de cita. Con estas listas cita.js dibuja las casillas del formulario.
export const SERVICIOS = {
    revision: ['Diagnóstico computarizado', 'Inspección de la computadora (ECU)', 'Revisión de motor de arranque', 'Revisión de bomba de combustible', 'Revisión del sistema de inyección'],
    reparacion: ['Reparación de motor', 'Reparación de transmisión', 'Cambio de correa de tiempo', 'Cambio de disco y pastillas de frenos', 'Cambio de balineras', 'Cambio de platos', 'Cambio de sensores', 'Servicio eléctrico y electrónico'],
    adicionales: ['Mantenimiento preventivo', 'Cambio de aceite de motor', 'Cambio de aceite de transmisión', 'Cambio de líquido de frenos', 'Cambio de filtro de motor', 'Cambio de filtro de aceite', 'Cambio de filtro de aire acondicionado', 'Alineación y balanceo', 'Limpieza de inyectores']
};

// Precio de lista de cada servicio en balboas, sin ITBMS. Se muestran en la cita y se proponen al facturar.
export const PRECIOS = {
    'Diagnóstico computarizado': 35, 'Inspección de la computadora (ECU)': 45, 'Revisión de motor de arranque': 30,
    'Revisión de bomba de combustible': 30, 'Revisión del sistema de inyección': 40,
    'Reparación de motor': 450, 'Reparación de transmisión': 350, 'Cambio de correa de tiempo': 180,
    'Cambio de disco y pastillas de frenos': 60, 'Cambio de balineras': 45, 'Cambio de platos': 150,
    'Cambio de sensores': 35, 'Servicio eléctrico y electrónico': 50,
    'Mantenimiento preventivo': 85, 'Cambio de aceite de motor': 45, 'Cambio de aceite de transmisión': 60,
    'Cambio de líquido de frenos': 35, 'Cambio de filtro de motor': 15, 'Cambio de filtro de aceite': 12,
    'Cambio de filtro de aire acondicionado': 15, 'Alineación y balanceo': 35, 'Limpieza de inyectores': 55
};

// Precio de lista de un servicio del catálogo, o undefined si la descripción es una línea libre.
export const precioDeServicio = (descripcion) => {
    const clave = Object.keys(PRECIOS).find((s) => s.toLowerCase() === descripcion.trim().toLowerCase());
    return clave === undefined ? undefined : PRECIOS[clave];
};

// Tasa del ITBMS (solo para el total estimado; el total real lo calcula la API).
export const TASA_ITBMS = 0.07;

// Estados de un abono.
export const ESTADOS_ABONO = ['Solicitado', 'Recibido', 'Anulado'];

// ───────── Roles y actividades del personal ─────────
// Qué roles pueden hacer cada actividad. Sirve para mostrar u ocultar botones; la API también lo comprueba.

// Rol -> nombre que ve el usuario. "admin" es el usuario maestro.
export const ROLES = { admin: 'Maestro (administrador)', recepcion: 'Recepción', mecanico: 'Mecánico', caja: 'Caja / Facturación', cliente: 'Cliente' };

// Roles que el maestro puede asignar al crear personal.
export const ROLES_ASIGNABLES = ['recepcion', 'mecanico', 'caja'];

// Actividad (permiso) -> texto que ve el maestro al elegir un rol.
export const ACTIVIDADES = {
    'citas.ver': 'Ver las citas',
    'citas.gestionar': 'Aprobar citas, cambiar su estado y escribir notas',
    'clientes.ver': 'Ver y editar clientes',
    'clientes.eliminar': 'Eliminar clientes',
    'abonos.solicitar': 'Solicitar abonos por refacciones o insumos',
    'abonos.cobrar': 'Registrar los abonos recibidos',
    'facturas.ver': 'Ver facturas',
    'facturas.crear': 'Crear facturas y enviarlas por correo',
    'reportes.ver': 'Descargar reportes',
    'usuarios.gestionar': 'Crear usuarios y asignarles su rol'
};

// Rol -> actividades que puede hacer.
export const PERMISOS = {
    admin: Object.keys(ACTIVIDADES),
    recepcion: ['citas.ver', 'citas.gestionar', 'clientes.ver', 'abonos.solicitar', 'facturas.ver'],
    mecanico: ['citas.ver', 'citas.gestionar', 'abonos.solicitar'],
    caja: ['citas.ver', 'abonos.cobrar', 'facturas.ver', 'facturas.crear', 'reportes.ver']
};

export const tienePermiso = (rol, permiso) => PERMISOS[rol]?.includes(permiso) ?? false;
