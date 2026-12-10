const NUMERO_WHATSAPP = import.meta.env.VITE_WHATSAPP_NUMBER || ''

export function normalizarNumeroWhatsApp(numero) {
  return String(numero || '').replace(/\D/g, '')
}

export function whatsappConfigurado() {
  return normalizarNumeroWhatsApp(NUMERO_WHATSAPP).length >= 8
}

function money(valor) {
  return Number(valor || 0).toFixed(2)
}

export function construirMensajePedido({ pedidoId, productos = [], total = 0, metodoPago = '', cliente = null }) {
  const lineas = [`Hola Qpique! Quiero confirmar mi pedido${pedidoId ? ` #${pedidoId}` : ''}:`, '']

  productos.forEach(p => {
    lineas.push(`• ${p.cantidad}x ${p.nombre} — $${money(Number(p.precio) * Number(p.cantidad))}`)
  })

  lineas.push('', `Total: $${money(total)}`)

  if (metodoPago) lineas.push(`Método de pago: ${metodoPago}`)

  const nombre = [cliente?.nombre, cliente?.apellido].filter(Boolean).join(' ').trim()
  const datosCliente = [nombre, cliente?.email].filter(Boolean).join(' · ')
  if (datosCliente) lineas.push(`Cliente: ${datosCliente}`)

  return lineas.join('\n')
}

export function construirEnlaceWhatsApp(mensaje, numero = NUMERO_WHATSAPP) {
  const destino = normalizarNumeroWhatsApp(numero)
  if (destino.length < 8) return ''
  return `https://wa.me/${destino}?text=${encodeURIComponent(mensaje)}`
}

export function abrirWhatsApp(mensaje, numero = NUMERO_WHATSAPP) {
  const url = construirEnlaceWhatsApp(mensaje, numero)
  if (!url) return false
  window.open(url, '_blank', 'noopener,noreferrer')
  return true
}
