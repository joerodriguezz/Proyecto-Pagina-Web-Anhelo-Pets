import { describe, it, expect, vi } from 'vitest'
import { useToast } from '../composables/useToast'

describe('useToast', () => {
  it('muestra y oculta el toast automáticamente tras durationMs', () => {
    vi.useFakeTimers()
    const { toast, showToast } = useToast(2000)

    showToast('Guardado', 'exito')
    expect(toast.value).toEqual({ visible: true, tipo: 'exito', texto: 'Guardado' })

    vi.advanceTimersByTime(2000)
    expect(toast.value.visible).toBe(false)
    vi.useRealTimers()
  })
})
