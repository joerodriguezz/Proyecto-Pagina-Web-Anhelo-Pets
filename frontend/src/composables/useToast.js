import { ref, onBeforeUnmount, getCurrentInstance } from 'vue'

/**
 * Composable reutilizable para notificaciones toast con limpieza automática del timer.
 */
export function useToast(durationMs = 3000) {
  const toast = ref({ visible: false, tipo: 'exito', texto: '' })
  let timer = null

  function showToast(texto, tipo = 'exito') {
    clearTimeout(timer)
    toast.value = { visible: true, tipo, texto }
    timer = setTimeout(() => {
      toast.value.visible = false
    }, durationMs)
  }

  function hideToast() {
    clearTimeout(timer)
    toast.value.visible = false
  }

  if (getCurrentInstance()) {
    onBeforeUnmount(() => {
      clearTimeout(timer)
    })
  }

  return { toast, showToast, hideToast }
}
