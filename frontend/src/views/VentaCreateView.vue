<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api, assetUrl, errorMessage } from '../api/http'
import { auth } from '../stores/auth'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'
import EmptyState from '../components/EmptyState.vue'
import ProductoImagenModal from '../components/ProductoImagenModal.vue'

const route = useRoute()
const router = useRouter()
const toast = useToasts()

const esStaff = computed(() => auth.isStaff.value)
const esCompraCliente = computed(() => !esStaff.value)

const productos = ref([])
const clientes = ref([])
const clienteSeleccionadoId = ref('')
const clienteSeleccionado = ref(null)

const metodosPago = [
  { value: 'Efectivo', label: 'Efectivo' },
  { value: 'MercadoPago', label: 'Mercado Pago' },
  { value: 'Tarjeta', label: 'Tarjeta' }
]
const metodoPago = ref('Efectivo')

const busqueda = ref('')
const paginaActual = ref(1)
const porPagina = ref(4)

const nuevoCliente = reactive({ nombre: '', apellido: '', telefono: '', email: '' })

const cargando = ref(false)
const cargandoDatos = ref(true)

const modalSeleccionCliente = ref(null)
const modalNuevoCliente = ref(null)
const modalVentaExitosa = ref(null)
const visorImagen = ref(null)

let guardarCarrito = true
let redirectTimer = null

const totalVenta = computed(() =>
  productos.value.reduce((sum, p) => sum + Number(p.precio || 0) * Number(p.cantidad || 0), 0)
)

const clientesFiltrados = computed(() => {
  if (!busqueda.value) return clientes.value
  const b = busqueda.value.toLowerCase()
  return clientes.value.filter(c =>
    (c.nombre || '').toLowerCase().includes(b) || (c.apellido || '').toLowerCase().includes(b)
  )
})

const clientesFiltradosPaginados = computed(() => {
  const start = (paginaActual.value - 1) * porPagina.value
  return clientesFiltrados.value.slice(start, start + porPagina.value)
})

const totalPaginas = computed(() => Math.ceil(clientesFiltrados.value.length / porPagina.value) || 1)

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

function guardarSession() {
  if (guardarCarrito) sessionStorage.setItem('productosVenta', JSON.stringify(productos.value))
}

// Los productos vienen del carrito de Productos; se refrescan precio y stock antes de confirmar.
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

async function cargarClientes() {
  if (!esStaff.value) return
  try {
    const { data } = await api.get('/api/ClientesApi')
    clientes.value = Array.isArray(data) ? data : []
  } catch (err) {
    console.error(err)
    toast.error(`No se pudieron cargar los clientes. ${errorMessage(err)}`)
  }
}

function cantidadValida() {
  return productos.value.length > 0 && productos.value.every(p => p.cantidad > 0 && p.cantidad <= p.stock)
}

function incrementarCantidad(item) { if (item.cantidad < item.stock) item.cantidad++ }
function decrementarCantidad(item) { if (item.cantidad > 1) item.cantidad-- }

function seleccionarCliente(cliente) {
  clienteSeleccionadoId.value = cliente.id
  clienteSeleccionado.value = cliente
  if (window.bootstrap && modalSeleccionCliente.value) {
    window.bootstrap.Modal.getInstance(modalSeleccionCliente.value)?.hide()
  }
}

async function crearClienteDesdeModal() {
  if (!nuevoCliente.nombre.trim() || !nuevoCliente.apellido.trim()) {
    toast.error('El nombre y el apellido son obligatorios.')
    return
  }
  try {
    const { data } = await api.post('/api/ClientesApi', {
      nombre: nuevoCliente.nombre.trim(),
      apellido: nuevoCliente.apellido.trim(),
      telefono: nuevoCliente.telefono,
      email: nuevoCliente.email
    })
    clientes.value.push(data)
    Object.assign(nuevoCliente, { nombre: '', apellido: '', telefono: '', email: '' })
    if (window.bootstrap && modalNuevoCliente.value) {
      window.bootstrap.Modal.getInstance(modalNuevoCliente.value)?.hide()
    }
    seleccionarCliente(data)
    toast.success('Cliente creado y seleccionado.')
  } catch (err) {
    console.error(err)
    toast.error(`Error al crear cliente: ${errorMessage(err)}`)
  }
}

function irAlListado() { router.push(esStaff.value ? '/ventas' : '/mis-compras') }

// El cliente confirma el pedido y pasa a elegir el método de pago en una vista aparte.
function confirmarCompra() {
  if (!cantidadValida()) {
    toast.error('Hay productos con cantidades inválidas.')
    return
  }
  guardarCarrito = true
  guardarSession()
  router.push({ name: 'pago' })
}

async function confirmarVenta() {
  if (!cantidadValida()) {
    toast.error('Hay productos con cantidades inválidas.')
    return
  }
  if (esStaff.value && !clienteSeleccionadoId.value) {
    toast.error('Seleccioná un cliente para continuar.')
    return
  }

  cargando.value = true
  try {
    const payload = {
      metodoPago: metodoPago.value,
      detalles: productos.value.map(p => ({ productoId: p.id, cantidad: p.cantidad }))
    }
    if (esStaff.value) payload.clienteId = clienteSeleccionadoId.value

    await api.post('/api/VentasApi', payload)
    guardarCarrito = false
    sessionStorage.removeItem('productosVenta')
    productos.value = []

    if (window.bootstrap && modalVentaExitosa.value) {
      window.bootstrap.Modal.getOrCreateInstance(modalVentaExitosa.value).show()
      redirectTimer = setTimeout(() => window.bootstrap.Modal.getInstance(modalVentaExitosa.value)?.hide(), 1800)
    } else {
      irAlListado()
    }
  } catch (err) {
    console.error(err)
    toast.error(`Error al realizar la compra: ${errorMessage(err)}`)
  } finally {
    cargando.value = false
  }
}

onMounted(async () => {
  modalVentaExitosa.value?.addEventListener('hidden.bs.modal', irAlListado)
  try {
    const data = sessionStorage.getItem('productosVenta')
    const guardados = data ? JSON.parse(data) : []
    productos.value = Array.isArray(guardados) ? guardados.map(p => normalizarProducto(p)) : []
  } catch (err) {
    console.error(err)
    productos.value = []
  }
  await Promise.all([cargarClientes(), actualizarProductos()])
  cargandoDatos.value = false
})

watch(productos, guardarSession, { deep: true })
watch(busqueda, () => { paginaActual.value = 1 })

onBeforeUnmount(() => {
  clearTimeout(redirectTimer)
  modalVentaExitosa.value?.removeEventListener('hidden.bs.modal', irAlListado)
})
</script>

<template>
  <div class="stack-lg">
    <PageHeader :eyebrow="esStaff ? 'Operaciones' : 'Tienda online'" :title="esStaff ? 'Confirmar venta' : 'Finalizar compra'"
      icon="bi bi-cart-check"
      :subtitle="esStaff ? 'Revisá los productos, elegí el cliente y confirmá la operación.' : 'Revisá tu pedido y confirmá la compra. Después elegirás cómo pagar.'">
      <template #actions>
        <RouterLink to="/productos" class="btn btn-outline-secondary">
          <i class="bi bi-arrow-left me-1"></i> Volver a productos
        </RouterLink>
      </template>
    </PageHeader>

    <div v-if="cargandoDatos" class="panel text-center py-5" role="status">
      <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
      <p class="text-muted mt-3 mb-0">Preparando la venta...</p>
    </div>

    <template v-else>
      <section class="panel">
        <div class="row g-3 align-items-end mb-4">
          <div v-if="esStaff" class="col-md">
            <label class="form-label" for="clienteSeleccionado">Cliente</label>
            <input id="clienteSeleccionado" type="text" readonly class="form-control fw-semibold"
              :value="clienteSeleccionado ? `${clienteSeleccionado.nombre} ${clienteSeleccionado.apellido}` : ''"
              placeholder="Ningún cliente seleccionado" />
          </div>
          <div v-else class="col-md">
            <label class="form-label">Comprando como</label>
            <div class="form-control bg-light fw-semibold">
              {{ auth.state.user?.nombre }} {{ auth.state.user?.apellido }}
              <span class="text-muted fw-normal small ms-2">{{ auth.state.user?.email }}</span>
            </div>
          </div>
          <div v-if="esStaff" class="col-md-4">
            <label class="form-label" for="metodoPago">Método de pago</label>
            <select id="metodoPago" v-model="metodoPago" class="form-select">
              <option v-for="metodo in metodosPago" :key="metodo.value" :value="metodo.value">
                {{ metodo.label }}
              </option>
            </select>
          </div>
          <div v-if="esStaff" class="col-md-auto">
            <button type="button" class="btn btn-outline-primary" data-bs-toggle="modal"
              data-bs-target="#modalSeleccionCliente">
              <i class="bi bi-person-plus me-1"></i> Seleccionar cliente
            </button>
          </div>
        </div>

        <div v-if="productos.length" class="row g-3">
          <div v-for="item in productos" :key="item.id" class="col-md-6 col-xl-4">
            <article class="card h-100">
              <button type="button" class="product-image-button" :aria-label="`Ampliar imagen y ver descripción de ${item.nombre}`"
                @click="visorImagen?.abrir(item)">
                <img :src="assetUrl(item.imagenUrl)" class="card-img-top product-image" alt="" />
                <span class="product-image-button__zoom"><i class="bi bi-zoom-in"></i></span>
              </button>
              <div class="card-body d-flex flex-column">
                <h3 class="card-title">{{ item.nombre }}</h3>
                <p class="card-text small line-clamp-2 mb-2">{{ item.descripcion }}</p>
                <div class="d-flex justify-content-between small mb-3">
                  <span class="amount">${{ money(item.precio) }}</span>
                  <span class="text-muted">Stock: {{ item.stock }}</span>
                </div>
                <div class="d-flex align-items-center gap-2 mb-3">
                  <span class="small fw-semibold">Cantidad</span>
                  <div class="input-group input-group-sm no-spinners max-w-130">
                    <button class="btn btn-outline-secondary" type="button" aria-label="Disminuir cantidad"
                      :disabled="item.cantidad <= 1" @click="decrementarCantidad(item)">−</button>
                    <input v-model.number="item.cantidad" type="number" class="form-control text-center" min="1"
                      :max="item.stock" />
                    <button class="btn btn-outline-secondary" type="button" aria-label="Aumentar cantidad"
                      :disabled="item.cantidad >= item.stock" @click="incrementarCantidad(item)">+</button>
                  </div>
                </div>
                <div class="d-flex justify-content-between align-items-center mt-auto border-top pt-3">
                  <span class="text-muted small">Subtotal</span>
                  <span class="amount">${{ money(item.precio * item.cantidad) }}</span>
                </div>
              </div>
            </article>
          </div>
        </div>

        <EmptyState v-else icon="bi-cart" title="No hay productos en la venta"
          text="Volvé al catálogo para seleccionar los productos.">
          <RouterLink to="/productos" class="btn btn-primary btn-sm">Ir al catálogo</RouterLink>
        </EmptyState>

        <div v-if="productos.length" class="divider"></div>
        <div v-if="productos.length" class="d-flex flex-wrap justify-content-between align-items-center gap-3">
          <div class="fs-5">Total de la venta: <span class="amount fs-3">${{ money(totalVenta) }}</span></div>
          <button type="button" class="btn btn-success btn-lg" :disabled="(esStaff && !clienteSeleccionadoId) || !cantidadValida() || cargando"
            @click="esCompraCliente ? confirmarCompra() : confirmarVenta()">
            <span v-if="cargando" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
            <i v-else class="bi bi-check2-circle me-1"></i>
            {{ esStaff ? 'Confirmar venta' : 'Confirmar compra' }}
          </button>
        </div>
      </section>
    </template>

    <!-- Seleccionar cliente -->
    <div id="modalSeleccionCliente" ref="modalSeleccionCliente" class="modal fade" tabindex="-1"
      aria-labelledby="modalSeleccionClienteLabel" aria-hidden="true">
      <div class="modal-dialog modal-lg modal-dialog-scrollable">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalSeleccionClienteLabel" class="modal-title"><i class="bi bi-people me-2"></i>Seleccionar cliente</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
          </div>
          <div class="modal-body">
            <div class="row g-2 mb-3">
              <div class="col">
                <div class="search-field">
                  <i class="bi bi-search"></i>
                  <input v-model="busqueda" type="search" class="form-control" placeholder="Buscar por nombre o apellido..."
                    aria-label="Buscar clientes" />
                </div>
              </div>
              <div class="col-auto">
                <button type="button" class="btn btn-outline-primary" data-bs-toggle="modal"
                  data-bs-target="#modalNuevoCliente">
                  <i class="bi bi-plus-lg me-1"></i> Nuevo cliente
                </button>
              </div>
            </div>

            <div v-if="clientesFiltradosPaginados.length" class="row row-cols-1 row-cols-md-2 g-3">
              <div v-for="cliente in clientesFiltradosPaginados" :key="cliente.id" class="col">
                <article class="card h-100">
                  <div class="card-body d-flex align-items-center gap-3">
                    <img :src="assetUrl(cliente.avatar)" alt="" class="avatar-sm rounded-circle" />
                    <div class="flex-grow-1 min-w-0">
                      <div class="fw-semibold text-truncate">{{ cliente.nombre }} {{ cliente.apellido }}</div>
                      <div class="text-muted small">{{ cliente.telefono || 'Sin teléfono' }}</div>
                    </div>
                    <button type="button" class="btn btn-sm btn-outline-primary" @click="seleccionarCliente(cliente)">
                      Elegir
                    </button>
                  </div>
                </article>
              </div>
            </div>
            <EmptyState v-else icon="bi-person-x" title="Sin resultados" text="No se encontraron clientes." />

            <nav v-if="clientesFiltrados.length > porPagina" aria-label="Paginación de clientes" class="mt-3">
              <ul class="pagination justify-content-center flex-wrap mb-0">
                <li class="page-item" :class="{ disabled: paginaActual === 1 }">
                  <button class="page-link" type="button" @click="paginaActual = Math.max(1, paginaActual - 1)">Anterior</button>
                </li>
                <li v-for="p in totalPaginas" :key="p" class="page-item" :class="{ active: p === paginaActual }">
                  <button class="page-link" type="button" @click="paginaActual = p">{{ p }}</button>
                </li>
                <li class="page-item" :class="{ disabled: paginaActual === totalPaginas }">
                  <button class="page-link" type="button" @click="paginaActual = Math.min(totalPaginas, paginaActual + 1)">Siguiente</button>
                </li>
              </ul>
            </nav>
          </div>
        </div>
      </div>
    </div>

    <!-- Nuevo cliente -->
    <div id="modalNuevoCliente" ref="modalNuevoCliente" class="modal fade" tabindex="-1"
      aria-labelledby="modalNuevoClienteLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <form @submit.prevent="crearClienteDesdeModal">
            <div class="modal-header">
              <h5 id="modalNuevoClienteLabel" class="modal-title"><i class="bi bi-person-plus me-2"></i>Nuevo cliente</h5>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
            </div>
            <div class="modal-body">
              <div class="row g-3">
                <div class="col-md-6">
                  <label class="form-label" for="nuevoNombre">Nombre</label>
                  <input id="nuevoNombre" v-model="nuevoCliente.nombre" class="form-control" placeholder="Nombre" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="nuevoApellido">Apellido</label>
                  <input id="nuevoApellido" v-model="nuevoCliente.apellido" class="form-control" placeholder="Apellido" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="nuevoTelefono">Teléfono</label>
                  <input id="nuevoTelefono" v-model="nuevoCliente.telefono" class="form-control" placeholder="Opcional" />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="nuevoEmail">Email</label>
                  <input id="nuevoEmail" v-model="nuevoCliente.email" type="email" class="form-control" placeholder="Opcional" />
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Cancelar</button>
              <button type="submit" class="btn btn-primary">Crear y seleccionar</button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Venta exitosa -->
    <div id="modalVentaExitosa" ref="modalVentaExitosa" class="modal fade" tabindex="-1"
      aria-labelledby="modalVentaExitosaLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content text-center">
          <div class="modal-body p-5">
            <span class="feature-card__icon icon-success-lg mx-auto mb-3">
              <i class="bi bi-check2-circle"></i>
            </span>
            <h2 id="modalVentaExitosaLabel" class="h4">{{ esStaff ? 'Venta registrada' : '¡Compra confirmada!' }}</h2>
            <p class="text-muted mb-0">{{ esStaff ? 'La venta se guardó correctamente. Redirigiendo al listado...' : 'Tu pedido fue registrado correctamente. Te mostramos tus compras...' }}</p>
          </div>
        </div>
      </div>
    </div>

    <ProductoImagenModal ref="visorImagen" />
  </div>
</template>
