import { describe, it, expect } from 'vitest'
import { groupHealthRecordsByAnimal } from '../services/healthServices'

describe('groupHealthRecordsByAnimal', () => {
  it('agrupa por recordType explícito y lee clinica', () => {
    const records = [
      {
        animalMedicalRecordId: 1,
        animalId: 'ANM-000001',
        veterinarianName: 'Dra. López',
        diagnosis: 'Control anual',
        treatment: 'Ninguno',
        recordType: 'historial',
        notes: JSON.stringify({ clinica: 'Vet Quepos', peso: '12 kg', observaciones: 'Sano' }),
        visitDate: '2026-11-10',
        createdAt: '2026-11-10T10:00:00Z',
      },
      {
        animalMedicalRecordId: 2,
        animalId: 'ANM-000001',
        veterinarianName: 'Dra. López',
        diagnosis: 'Vacuna: Rabia',
        treatment: 'Rabia',
        recordType: 'vacuna',
        notes: JSON.stringify({ tipoVacuna: 'Rabia', proximaDosis: '2027-11-10', clinica: 'Vet Quepos' }),
        visitDate: '2026-11-10',
        createdAt: '2026-11-10T10:00:00Z',
      },
    ]

    const grouped = groupHealthRecordsByAnimal(records)
    expect(grouped['ANM-000001'].medicalHistory).toHaveLength(1)
    expect(grouped['ANM-000001'].medicalHistory[0].clinica).toBe('Vet Quepos')
    expect(grouped['ANM-000001'].vaccines).toHaveLength(1)
    expect(grouped['ANM-000001'].vaccines[0].tipo).toBe('Rabia')
    expect(grouped['ANM-000001'].treatments).toHaveLength(0)
  })

  it('mantiene compatibilidad con registros legados sin recordType usando notes.tipo', () => {
    const records = [
      {
        animalMedicalRecordId: 3,
        animalId: 'ANM-000002',
        veterinarianName: 'Dr. Mora',
        diagnosis: 'Tratamiento: Desparasitación',
        treatment: 'Ivermectina',
        notes: JSON.stringify({ tipo: 'tratamiento', tipoTratamiento: 'Desparasitación', dosis: '5ml' }),
        visitDate: '2026-11-01',
      },
    ]

    const grouped = groupHealthRecordsByAnimal(records)
    expect(grouped['ANM-000002'].treatments).toHaveLength(1)
    expect(grouped['ANM-000002'].treatments[0].medicamento).toBe('Ivermectina')
    expect(grouped['ANM-000002'].treatments[0].dosis).toBe('5ml')
  })
})
