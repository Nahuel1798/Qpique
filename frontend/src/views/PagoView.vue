<script setup>
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api, assetUrl, errorMessage } from '../api/http'
import { auth } from '../stores/auth'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'
import EmptyState from '../components/EmptyState.vue'
import { abrirWhatsApp, construirMensajePedido, whatsappConfigurado } from '../utils/whatsapp'

const router = useRouter()
const toast = useToasts()

const whatsappDisponible = whatsappConfigurado()

const metodosPago = [
  {
    value: 'MercadoPago',
    label: 'Mercado Pago',
    desc: 'Pagá con tu cuenta o el saldo de Mercado Pago.',
    icon: 'bi-wallet2'
  },
  {
    value: 'Tarjeta',
    label: 'Tarjeta',
    desc: 'Pagá con tarjeta de débito o crédito.',
    icon: 'bi-credit-card'
  }
]

const productos = ref([])
const metodoPago = ref('')
const cargandoDatos = ref(true)
const procesando = ref(false)
const modalPagoExitoso = ref(null)
const pedidoConfirmado = ref(null)

const totalVenta = computed(() =>
  productos.value.reduce((sum, p) => sum + Number(p.precio || 0) * Number(p.cantidad || 0), 0)
)

function money(valor) { return Number(valor || 0).toFixed(2) }

function normalizarProducto(p, anterior = null) {
  const stock = Number(p.stock ?? 0)
  let cantidad = Number(anterior?.cantidad ?? p.cantidad ?? 1)
  if (!Number.isFinite(cantidad) || cantidad < 1) cantidad = 1
  if (stock > 0 && cantidad > stock) cantidad = stock
  return {
    ...p,
    id: Number(p.id),
    nombre: p.nombre || '',
    descripcion: p.descripcion || '',
    imagenUrl: p.imagenUrl || '/img/sinimagen.jpg',
    precio: Number(p.precio || 0),
    stock,
    cantidad
  }
}

function cantidadValida() {
  return productos.value.length > 0 && productos.value.every(p => p.cantidad > 0 && p.cantidad <= p.stock)
}

// Se refrescan precio y stock antes de registrar la venta.
async function actualizarProductos() {
  if (!productos.value.length) return
  const ids = productos.value.map(p => p.id).filter(Boolean).join(',')
  if (!ids) return
  try {
    const { data } = await api.get('/api/ProductosApi/Ids', { params: { ids } })
    const actualizados = new Map((data || []).map(p => [Number(p.id), p]))
    productos.value = productos.value.map(p => {
      const actual = actualizados.get(p.id)
      return actual ? normalizarProducto({ ...p, ...actual }, p) : p
    })
  } catch (err) {
    console.error(err)
    toast.error(`No se pudo actualizar el stock de los productos. ${errorMessage(err)}`)
  }
}

function irAMisCompras() { router.push('/mis-compras') }

function verMisCompras() {
  const modal = modalPagoExitoso.value
  const instancia = window.bootstrap && modal ? window.bootstrap.Modal.getInstance(modal) : null
  if (instancia) {
    // El evento hidden.bs.modal navega a Mis compras.
    instancia.hide()
    return
  }
  irAMisCompras()
}

function enviarPorWhatsApp() {
  if (!pedidoConfirmado.value) return
  const mensaje = construirMensajePedido(pedidoConfirmado.value)
  if (!abrirWhatsApp(mensaje)) {
    toast.error('No se pudo abrir WhatsApp. Revisá la configuración del número de contacto.')
  }
}

async function confirmarPago() {
  if (procesando.value) return
  if (!metodoPago.value) {
    toast.error('Elegí un método de pago para continuar.')
    return
  }
  if (!cantidadValida()) {
    toast.error('Hay productos con cantidades inválidas o sin stock suficiente.')
    return
  }

  procesando.value = true
  try {
    const { data } = await api.post('/api/VentasApi', {
      metodoPago: metodoPago.value,
      detalles: productos.value.map(p => ({ productoId: p.id, cantidad: p.cantidad }))
    })

    const metodo = metodosPago.find(m => m.value === metodoPago.value)
    pedidoConfirmado.value = {
      pedidoId: data?.id ?? null,
      productos: productos.value.map(p => ({ ...p })),
      total: Number(data?.total ?? totalVenta.value),
      metodoPago: metodo?.label || metodoPago.value,
      cliente: auth.state.user
    }

    sessionStorage.removeItem('productosVenta')
    productos.value = []

    if (window.bootstrap && modalPagoExitoso.value) {
      window.bootstrap.Modal.getOrCreateInstance(modalPagoExitoso.value).show()
    } else {
      irAMisCompras()
    }
  } catch (err) {
    console.error(err)
    toast.error(`Error al realizar el pago: ${errorMessage(err)}`)
  } finally {
    procesando.value = false
  }
}

onMounted(async () => {
  modalPagoExitoso.value?.addEventListener('hidden.bs.modal', irAMisCompras)
  try {
    const data = sessionStorage.getItem('productosVenta')
    const guardados = data ? JSON.parse(data) : []
    productos.value = Array.isArray(guardados) ? guardados.map(p => normalizarProducto(p)) : []
  } catch (err) {
    console.error(err)
    productos.value = []
  }
  await actualizarProductos()
  cargandoDatos.value = false
})

onBeforeUnmount(() => {
  modalPagoExitoso.value?.removeEventListener('hidden.bs.modal', irAMisCompras)
})
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Tienda online" title="Método de pago" icon="bi bi-credit-card"
      subtitle="Elegí cómo querés pagar tu compra para finalizarla.">
      <template #actions>
        <RouterLink to="/comprar" class="btn btn-outline-secondary">
          <i class="bi bi-arrow-left me-1"></i> Volver al pedido
        </RouterLink>
      </template>
    </PageHeader>

    <div v-if="cargandoDatos" class="panel text-center py-5" role="status">
      <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
      <p class="text-muted mt-3 mb-0">Preparando el pago...</p>
    </div>

    <section v-else-if="!productos.length" class="panel">
      <EmptyState icon="bi-cart" title="No hay productos para pagar"
        text="Tu carrito está vacío. Volvé al catálogo para seleccionar los productos.">
        <RouterLink to="/productos" class="btn btn-primary btn-sm">Ir al catálogo</RouterLink>
      </EmptyState>
    </section>

    <div v-else class="row g-4">
      <div class="col-lg-7">
        <section class="panel h-100">
          <h2 class="h5 mb-3"><i class="bi bi-bag-check me-2"></i>Resumen del pedido</h2>

          <ul class="list-unstyled d-flex flex-column gap-3 mb-0">
            <li v-for="item in productos" :key="item.id" class="d-flex align-items-center gap-3">
              <img :src="assetUrl(item.imagenUrl)" alt="" class="rounded" width="56" height="56"
                style="object-fit: cover;" />
              <div class="flex-grow-1 min-w-0">
                <div class="fw-semibold text-truncate">{{ item.nombre }}</div>
                <div class="text-muted small">${{ money(item.precio) }} × {{ item.cantidad }}</div>
              </div>
              <span class="amount">${{ money(item.precio * item.cantidad) }}</span>
            </li>
          </ul>

          <div class="divider"></div>
          <div class="d-flex justify-content-between align-items-center fs-5">
            <span>Total a pagar</span>
            <span class="amount fs-3">${{ money(totalVenta) }}</span>
          </div>
        </section>
      </div>

      <div class="col-lg-5">
        <section class="panel h-100 d-flex flex-column">
          <h2 class="h5 mb-3"><i class="bi bi-credit-card me-2"></i>¿Cómo querés pagar?</h2>
          <p class="text-muted small">Seleccioná uno de los métodos disponibles para confirmar tu compra.</p>

          <div class="d-flex flex-column gap-3">
            <label v-for="metodo in metodosPago" :key="metodo.value" class="payment-option card"
              :class="{ 'is-selected': metodoPago === metodo.value }">
              <input v-model="metodoPago" type="radio" name="metodoPago" :value="metodo.value" class="visually-hidden" />
              <div class="card-body d-flex align-items-center gap-3">
                <span class="feature-card__icon mb-0 flex-shrink-0"><i class="bi" :class="metodo.icon"></i></span>
                <div class="flex-grow-1">
                  <div class="fw-semibold">{{ metodo.label }}</div>
                  <div class="text-muted small">{{ metodo.desc }}</div>
                </div>
                <i class="bi fs-5" :class="metodoPago === metodo.value ? 'bi-check-circle-fill text-primary' : 'bi-circle text-muted'"></i>
              </div>
            </label>
          </div>

          <button type="button" class="btn btn-success btn-lg w-100 mt-4"
            :disabled="!metodoPago || !cantidadValida() || procesando" @click="confirmarPago">
            <span v-if="procesando" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
            <i v-else class="bi bi-lock me-1"></i>
            Pagar ${{ money(totalVenta) }}
          </button>
          <p v-if="!cantidadValida()" class="text-danger small mb-0 mt-2">
            Algunos productos ya no tienen stock suficiente. Volvé al pedido para ajustar las cantidades.
          </p>
        </section>
      </div>
    </div>

    <!-- Pago exitoso -->
    <div id="modalPagoExitoso" ref="modalPagoExitoso" class="modal fade" tabindex="-1"
      aria-labelledby="modalPagoExitosoLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content text-center">
          <div class="modal-body p-5 pb-3">
            <span class="feature-card__icon icon-success-lg mx-auto mb-3">
              <i class="bi bi-check2-circle"></i>
            </span>
            <h2 id="modalPagoExitosoLabel" class="h4">¡Pedido registrado!</h2>
            <p v-if="pedidoConfirmado?.pedidoId" class="fw-semibold mb-2">Pedido #{{ pedidoConfirmado.pedidoId }}</p>
            <p class="text-muted mb-0">
              Tu compra quedó registrada correctamente.
              <template v-if="whatsappDisponible">Enviá el resumen por WhatsApp para coordinar el pago y la entrega.</template>
            </p>
          </div>
          <div class="modal-footer justify-content-center border-0 pt-0 pb-4 gap-2">
            <button v-if="whatsappDisponible" type="button" class="btn btn-success" @click="enviarPorWhatsApp">
              <i class="bi bi-whatsapp me-1"></i> Enviar pedido por WhatsApp
            </button>
            <button type="button" class="btn btn-outline-secondary" @click="verMisCompras">
              <i class="bi bi-bag-check me-1"></i> Ver mis compras
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
