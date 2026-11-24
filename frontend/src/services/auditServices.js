import { get } from '../api/api'

// La auditoría la escribe el backend automáticamente (AuditSaveChangesInterceptor
// e inicios de sesión). El frontend solo la lee.
export const getAuditLogs = (params = {}) => {
    return get('/api/audit-logs', { params })
}

function parseJson(raw) {
    if (!raw) return null
    try {
        return JSON.parse(raw)
    } catch {
        return null
    }
}

function pad(n) {
    return String(n).padStart(2, '0')
}

// Convierte la fila del backend a la forma que usa Auditoria.vue.
// Fecha y hora en la zona horaria del navegador (no UTC).
export function mapAuditLogDto(dto) {
    const d = new Date(dto.occurredAt)
    return {
        id: dto.auditLogId,
        fecha: `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`,
        hora: `${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`,
        timestamp: d.getTime(),
        usuario: dto.username,
        usuarioId: dto.userId,
        rol: dto.userRoles || '—',
        modulo: dto.module,
        accion: dto.action,
        tipoAccion: dto.actionType,
        elemento: dto.entityLabel || dto.entityId || '—',
        elementoId: dto.entityId,
        descripcion: dto.description || '',
        estado: dto.success ? 'Exitoso' : 'Fallido',
        valoresAnteriores: parseJson(dto.oldValues),
        valoresNuevos: parseJson(dto.newValues),
    }
}
