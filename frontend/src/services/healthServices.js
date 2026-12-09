import { get, post, remove } from '../api/api'

export const getHealthRecords = () => {
    return get("/api/MedicalRecords")
}

export const getHealthRecordsByAnimal = (animalId) => {
    return get(`/api/MedicalRecords/animal/${animalId}`)
}

export const getHealthRecord = (id) => {
    return get(`/api/MedicalRecords/${id}`)
}

function toPayload(record) {
    // veterinarianId es un text tipo 'VET-000001' y es NOT NULL en la tabla.
    // createdBy lo pone el backend con el usuario del token.
    return {
        animalId: record.animalId,
        veterinarianId: record.veterinarianId,
        diagnosis: record.diagnosis || '',
        treatment: record.treatment || '',
        notes: record.notes || null,
        recordType: record.recordType || null,
        visitDate: record.visitDate || null,
    }
}

export const createHealthRecord = (record) => {
    return post("/api/MedicalRecords", toPayload(record))
}

// Guarda varios registros de una misma visita en una sola transacción:
// o se guardan todos o ninguno.
export const createHealthRecords = (records) => {
    return post("/api/MedicalRecords/batch", records.map(toPayload))
}

/* La tabla animal_medical_records no tiene columna de tipo, así que el
   tipo (historial / vacuna / tratamiento) y los campos propios de cada uno
   viajan como JSON dentro de `notes`. Esta es la única función que lo
   interpreta; la usan SaludAdminView y MascotasAdminView. */
function parsearNotas(notes) {
    if (!notes) return {}
    try {
        const parsed = JSON.parse(notes)
        return parsed && typeof parsed === 'object' ? parsed : { observaciones: String(parsed) }
    } catch {
        // Notas en texto libre (registros viejos o creados desde otro lado).
        return { observaciones: notes }
    }
}

export function groupHealthRecordsByAnimal(records) {
    const agrupado = {}
    for (const rec of records || []) {
        const extra = parsearNotas(rec.notes)
        const tipo = rec.recordType || extra.tipo
        const pid = rec.animalId
        if (!agrupado[pid]) agrupado[pid] = { medicalHistory: [], vaccines: [], treatments: [] }

        const base = {
            id: rec.animalMedicalRecordId,
            // El nombre real viene del backend; el guardado en notas queda de respaldo.
            vet: rec.veterinarianName || extra.vet || '',
            clinica: extra.clinica || '',
            observaciones: extra.observaciones || '',
            creadoEn: rec.createdAt || '',
        }

        if (tipo === 'vacuna') {
            agrupado[pid].vaccines.push({
                ...base,
                tipo: extra.tipoVacuna || '',
                fechaAplicacion: rec.visitDate || '',
                proximaDosis: extra.proximaDosis || '',
            })
        } else if (tipo === 'tratamiento') {
            agrupado[pid].treatments.push({
                ...base,
                tipo: extra.tipoTratamiento || '',
                medicamento: rec.treatment || '',
                dosis: extra.dosis || '',
                fecha: rec.visitDate || '',
            })
        } else {
            agrupado[pid].medicalHistory.push({
                ...base,
                fecha: rec.visitDate || '',
                peso: extra.peso || '',
                diagnostico: rec.diagnosis || '',
            })
        }
    }
    return agrupado
}

export const deleteHealthRecord = (id) => {
    return remove(`/api/MedicalRecords/${id}`)
}
