// Escapa texto antes de interpolarlo en HTML que se renderiza con v-html.
// Los nombres vienen de los usuarios: sin esto, un nombre como
// `<img src=x onerror=...>` ejecutaría código en la sesión del admin.
export function escapeHtml(value) {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;')
}
