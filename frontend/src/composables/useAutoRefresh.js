import { onMounted, onBeforeUnmount, getCurrentInstance } from 'vue'

/**
 * Refresca datos automáticamente al volver a la pestaña (visibilitychange / focus)
 * y de forma periódica mientras la pestaña está visible, evitando solapamientos.
 */
export function useAutoRefresh(callback, intervalMs = 30000, minGapMs = 4000) {
  let timer = null
  let lastRun = 0
  let inFlight = false

  async function trigger() {
    if (inFlight) return
    const now = Date.now()
    if (now - lastRun < minGapMs) return
    inFlight = true
    lastRun = now
    try {
      await callback()
    } catch {
      // Silencioso: el refresco en segundo plano no debe interrumpir la UI
    } finally {
      inFlight = false
    }
  }

  function onVisibilityChange() {
    if (typeof document !== 'undefined' && document.visibilityState === 'visible') {
      trigger()
    }
  }

  function onFocus() {
    trigger()
  }

  function start() {
    if (typeof document !== 'undefined') {
      document.addEventListener('visibilitychange', onVisibilityChange)
    }
    if (typeof window !== 'undefined') {
      window.addEventListener('focus', onFocus)
    }
    if (intervalMs > 0) {
      timer = setInterval(() => {
        if (typeof document === 'undefined' || document.visibilityState === 'visible') {
          trigger()
        }
      }, intervalMs)
    }
  }

  function stop() {
    clearInterval(timer)
    timer = null
    if (typeof document !== 'undefined') {
      document.removeEventListener('visibilitychange', onVisibilityChange)
    }
    if (typeof window !== 'undefined') {
      window.removeEventListener('focus', onFocus)
    }
  }

  if (getCurrentInstance()) {
    onMounted(start)
    onBeforeUnmount(stop)
  }

  return { trigger, start, stop }
}
