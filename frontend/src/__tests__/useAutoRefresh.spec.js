import { describe, it, expect, vi } from 'vitest'
import { useAutoRefresh } from '../composables/useAutoRefresh'

describe('useAutoRefresh', () => {
  it('respeta minGapMs y no solapa ejecuciones', async () => {
    vi.useFakeTimers()
    const fn = vi.fn().mockResolvedValue(undefined)
    const { trigger } = useAutoRefresh(fn, 0, 4000)

    await trigger()
    await trigger() // dentro de minGapMs -> ignorada
    expect(fn).toHaveBeenCalledTimes(1)

    vi.advanceTimersByTime(4000)
    await trigger()
    expect(fn).toHaveBeenCalledTimes(2)
    vi.useRealTimers()
  })
})
