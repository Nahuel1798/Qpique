import JsBarcode from 'jsbarcode'

const PREFIJO_CODIGO = 'QP'

const OPCIONES_BARCODE = {
  format: 'CODE128',
  width: 3,
  height: 90,
  margin: 16,
  displayValue: true,
  font: 'monospace',
  fontSize: 18,
  textMargin: 6,
  lineColor: '#111111'
}

/**
 * Código estable para un producto: QP + id con seis dígitos.
 * Ej.: el producto 12 genera QP000012.
 */
export function codigoBarraProducto(id) {
  const numero = Number(id)
  if (!Number.isInteger(numero) || numero <= 0) return ''
  return `${PREFIJO_CODIGO}${String(numero).padStart(6, '0')}`
}

/** Dibuja el código Code 128 en un canvas existente. */
export function dibujarCodigoBarra(canvas, codigo) {
  if (!canvas || !codigo) return false
  try {
    JsBarcode(canvas, codigo, { ...OPCIONES_BARCODE })
    return true
  } catch {
    return false
  }
}

/** Genera un canvas con el nombre del producto y su código de barras. */
function crearCanvasCodigoBarra(codigo, nombre = '') {
  const canvasBarra = document.createElement('canvas')
  if (!dibujarCodigoBarra(canvasBarra, codigo)) return null
  if (!nombre) return canvasBarra

  const margenSuperior = 48
  const margen = 24
  const ancho = Math.max(canvasBarra.width + margen * 2, 520)
  const canvas = document.createElement('canvas')
  canvas.width = ancho
  canvas.height = canvasBarra.height + margenSuperior + margen

  const ctx = canvas.getContext('2d')
  ctx.fillStyle = '#ffffff'
  ctx.fillRect(0, 0, canvas.width, canvas.height)
  ctx.fillStyle = '#111111'
  ctx.font = 'bold 22px system-ui, -apple-system, "Segoe UI", sans-serif'
  ctx.textAlign = 'center'
  ctx.fillText(nombre, canvas.width / 2, 32)
  ctx.drawImage(canvasBarra, (canvas.width - canvasBarra.width) / 2, margenSuperior)

  return canvas
}

function nombreArchivo(nombre, codigo) {
  const base = (nombre || 'producto')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-zA-Z0-9-_]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .toLowerCase()
  return `codigo-barras-${base || 'producto'}-${codigo}.png`
}

/** Descarga el código de barras del producto como imagen PNG. */
export function descargarCodigoBarraProducto(producto) {
  const codigo = codigoBarraProducto(producto?.id)
  if (!codigo) return false

  const canvas = crearCanvasCodigoBarra(codigo, producto?.nombre || '')
  if (!canvas) return false

  const enlace = document.createElement('a')
  enlace.href = canvas.toDataURL('image/png')
  enlace.download = nombreArchivo(producto?.nombre, codigo)
  document.body.appendChild(enlace)
  enlace.click()
  enlace.remove()
  return true
}
