<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { api, assetUrl, errorMessage } from '../api/http'

const router = useRouter()

const productos = ref([])
const clientes = ref([])
const clienteSeleccionadoId = ref('')
const clienteSeleccionado = ref(null)

const busqueda = ref('')
const paginaActual = ref(1)
const porPagina = ref(4)

const nuevoCliente = reactive({ nombre: '', apellido: '', telefono: '', email: '' })

const cargando = ref(false)
const cargandoDatos = ref(true)
const errorMensaje = ref('')

const modalSeleccionCliente = ref(null)
const modalNuevoCliente = ref(null)
const modalVentaExitosa = ref(null)

let guardarCarrito = true
let redirectTimer = null

const totalVenta = computed(() =>
  productos.value.reduce((sum, p) => sum + Number(p.precio || 0) * Number(p.cantidad || 0), 0)
)

const clientesFiltrados = computed(() => {
  if (!busqueda.value) return clientes.value
  const b = busqueda.value.toLowerCase()
  return clientes.value.filter(
    (c) => (c.nombre || '').toLowerCase().includes(b) || (c.apellido || '').toLowerCase().includes(b)
  )
})

const clientesFiltradosPaginados = computed(() => {
  const start = (paginaActual.value - 1) * porPagina.value
  return clientesFiltrados.value.slice(start, start + porPagina.value)
})

const totalPaginas = computed(() => Math.ceil(clientesFiltrados.value.length / porPagina.value))

function money(valor) {
  return Number(valor || 0).toFixed(2)
}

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
  const ids = productos.value.map((p) => p.id).filter(Boolean).join(',')
  if (!ids) return

  try {
    const { data } = await api.get('/api/ProductosApi/Ids', { params: { ids } })
    const actualizados = new Map((data || []).map((p) => [Number(p.id), p]))
    productos.value = productos.value.map((p) => {
      const actual = actualizados.get(p.id)
      return actual ? normalizarProducto({ ...p, ...actual }, p) : p
    })
  } catch (err) {
    console.error(err)
    errorMensaje.value = `No se pudo actualizar el stock de los productos. ${errorMessage(err)}`
  }
}

async function cargarClientes() {
  try {
    const { data } = await api.get('/api/ClientesApi')
    clientes.value = Array.isArray(data) ? data : []
  } catch (err) {
    console.error(err)
    errorMensaje.value = `No se pudieron cargar los clientes. ${errorMessage(err)}`
  }
}

function cantidadValida() {
  return productos.value.length > 0 && productos.value.every((p) => p.cantidad > 0 && p.cantidad <= p.stock)
}

function incrementarCantidad(item) {
  if (item.cantidad < item.stock) item.cantidad++
}

function decrementarCantidad(item) {
  if (item.cantidad > 1) item.cantidad--
}

function seleccionarCliente(cliente) {
  clienteSeleccionadoId.value = cliente.id
  clienteSeleccionado.value = cliente
  if (window.bootstrap && modalSeleccionCliente.value) {
    window.bootstrap.Modal.getInstance(modalSeleccionCliente.value)?.hide()
  }
}

async function crearClienteDesdeModal() {
  if (!nuevoCliente.nombre.trim() || !nuevoCliente.apellido.trim()) {
    alert('⚠️ Nombre y apellido obligatorios')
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
  } catch (err) {
    console.error(err)
    alert(`❌ Error al crear cliente: ${errorMessage(err)}`)
  }
}

function irAlListado() {
  router.push('/ventas')
}

async function confirmarVenta() {
  if (!cantidadValida()) {
    alert('⚠️ Hay productos con cantidades inválidas.')
    return
  }
  if (!clienteSeleccionadoId.value) {
    alert('⚠️ Seleccione un cliente.')
    return
  }

  cargando.value = true
  try {
    await api.post('/api/VentasApi', {
      clienteId: clienteSeleccionadoId.value,
      detalles: productos.value.map((p) => ({ productoId: p.id, cantidad: p.cantidad }))
    })

    guardarCarrito = false
    sessionStorage.removeItem('productosVenta')
    productos.value = []

    if (window.bootstrap && modalVentaExitosa.value) {
      window.bootstrap.Modal.getOrCreateInstance(modalVentaExitosa.value).show()
      redirectTimer = setTimeout(() => window.bootstrap.Modal.getInstance(modalVentaExitosa.value)?.hide(), 1500)
    } else {
      irAlListado()
    }
  } catch (err) {
    console.error(err)
    alert(`❌ Error al realizar la venta: ${errorMessage(err)}`)
  } finally {
    cargando.value = false
  }
}

onMounted(async () => {
  modalVentaExitosa.value?.addEventListener('hidden.bs.modal', irAlListado)

  try {
    const data = sessionStorage.getItem('productosVenta')
    const guardados = data ? JSON.parse(data) : []
    productos.value = Array.isArray(guardados) ? guardados.map((p) => normalizarProducto(p)) : []
  } catch (err) {
    console.error(err)
    productos.value = []
  }

  await Promise.all([cargarClientes(), actualizarProductos()])
  cargandoDatos.value = false
})

watch(productos, guardarSession, { deep: true })
watch(busqueda, () => (paginaActual.value = 1))

onBeforeUnmount(() => {
  clearTimeout(redirectTimer)
  modalVentaExitosa.value?.removeEventListener('hidden.bs.modal', irAlListado)
})
</script>

<template>
  <div class="container-fluid py-4">
    <div class="contenido-glass">
      <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
        <h2 class="mb-0">Confirmar Venta</h2>
        <RouterLink to="/productos" class="btn btn-outline-primary btn-sm">
          <i class="bi bi-arrow-left me-1"></i> Volver a productos
        </RouterLink>
      </div>

      <div v-if="errorMensaje" class="alert alert-danger">{{ errorMensaje }}</div>

      <div v-if="cargandoDatos" class="text-center my-5">
        <div class="spinner-border text-primary" role="status">
          <span class="visually-hidden">Cargando...</span>
        </div>
      </div>

      <div v-else-if="productos.length > 0">
        <!-- Seleccion de cliente arriba -->
        <div class="mb-4 d-flex align-items-center gap-3 flex-wrap">
          <input type="text" readonly class="form-control fw-bold"
            :value="clienteSeleccionado ? clienteSeleccionado.nombre + ' ' + clienteSeleccionado.apellido : ''"
            placeholder="Ningún cliente seleccionado" />
          <button class="btn btn-primary" data-bs-toggle="modal" data-bs-target="#modalSeleccionCliente" type="button">
            👤 Seleccionar Cliente
          </button>
        </div>

        <!-- Lista de productos -->
        <div class="row mb-3">
          <div v-for="item in productos" :key="item.id" class="col-md-4 mb-4">
            <div class="card h-100 shadow-sm rounded-3"
              :class="{ 'border-success': item.cantidad > 0, 'opacity-75': item.stock === 0 }">
              <img :src="assetUrl(item.imagenUrl)" class="card-img-top" style="height: 180px; object-fit: contain;"
                alt="Imagen producto" />

              <div class="card-body d-flex flex-column">
                <h5 class="card-title">{{ item.nombre }}</h5>
                <p class="card-text">{{ item.descripcion }}</p>

                <p class="mb-1 text-success"><i class="bi bi-tag-fill me-1"></i>
                  <strong>Precio:</strong> ${{ money(item.precio) }}
                </p>
                <p class="mb-2 text-muted small"><i class="bi bi-box me-1"></i>
                  <strong>Stock:</strong> {{ item.stock }}
                </p>

                <div class="mb-2 d-flex align-items-center">
                  <label class="me-2">Cantidad:</label>
                  <div class="input-group input-group-sm" style="width: 120px;">
                    <button class="btn btn-outline-secondary" type="button" :disabled="item.cantidad <= 1"
                      @click="decrementarCantidad(item)">-</button>
                    <input type="number" class="form-control text-center" v-model.number="item.cantidad" :min="1"
                      :max="item.stock" />
                    <button class="btn btn-outline-secondary" type="button" :disabled="item.cantidad >= item.stock"
                      @click="incrementarCantidad(item)">+</button>
                  </div>
                </div>
                <p class="mb-3"><strong>Subtotal:</strong> ${{ money(item.precio * item.cantidad) }}</p>
              </div>
            </div>
          </div>
        </div>

        <!-- Total -->
        <div class="mb-3 text-end text-white fs-5 fw-bold">Total: ${{ money(totalVenta) }}</div>

        <!-- Confirmar venta con spinner y validacion -->
        <div class="text-end">
          <button class="btn btn-success" :disabled="!clienteSeleccionadoId || !cantidadValida() || cargando"
            @click="confirmarVenta">
            <span v-if="cargando" class="spinner-border spinner-border-sm me-2"></span>
            ✅ Confirmar Venta
          </button>
        </div>
      </div>

      <div v-else>
        <p class="text-muted">No hay productos seleccionados.</p>
        <RouterLink to="/productos" class="btn btn-outline-primary">Ir a seleccionar productos</RouterLink>
      </div>
    </div>

    <!-- Modal Cliente -->
    <div class="modal fade" id="modalSeleccionCliente" tabindex="-1" aria-hidden="true" ref="modalSeleccionCliente">
      <div class="modal-dialog modal-lg modal-dialog-scrollable">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">Seleccionar Cliente</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
          </div>

          <div class="modal-body">
            <div class="input-group mb-3">
              <input v-model="busqueda" class="form-control" placeholder="Buscar por nombre o apellido..." />
              <button class="btn btn-outline-secondary" type="button" data-bs-toggle="modal"
                data-bs-target="#modalNuevoCliente">
                ➕ Nuevo Cliente
              </button>
            </div>

            <div class="row row-cols-1 row-cols-md-2 row-cols-lg-3 g-4">
              <div class="col" v-for="cliente in clientesFiltradosPaginados" :key="cliente.id">
                <div class="card h-100 shadow-sm border-0">
                  <div class="card-body d-flex flex-column align-items-center text-center">
                    <img src="/img/avatar.png" alt="Avatar" class="rounded-circle mb-3 shadow"
                      style="width: 80px; height: 80px; object-fit: cover;" />
                    <h5 class="card-title mb-2 text-primary fw-semibold">{{ cliente.nombre }} {{ cliente.apellido }}</h5>
                    <p class="text-muted mb-1"><i class="bi bi-telephone me-2"></i>{{ cliente.telefono || 'Sin teléfono' }}
                    </p>
                    <p class="text-muted mb-2"><i class="bi bi-envelope me-2"></i>{{ cliente.email || 'Sin email' }}</p>
                  </div>
                  <button class="btn btn-outline-primary btn-sm w-100" @click="seleccionarCliente(cliente)">
                    Seleccionar
                  </button>
                </div>
              </div>
            </div>

            <div v-if="clientesFiltrados.length === 0" class="text-center text-muted my-4">
              No se encontraron clientes.
            </div>

            <!-- Paginacion -->
            <nav class="mt-3">
              <ul class="pagination justify-content-center">
                <li class="page-item" :class="{ disabled: paginaActual === 1 }">
                  <button class="page-link" @click="paginaActual = Math.max(1, paginaActual - 1)">«</button>
                </li>
                <li class="page-item disabled">
                  <span class="page-link">Página {{ paginaActual }}</span>
                </li>
                <li class="page-item" :class="{ disabled: clientesFiltrados.length <= paginaActual * porPagina }">
                  <button class="page-link" @click="paginaActual = Math.min(totalPaginas, paginaActual + 1)">»</button>
                </li>
              </ul>
            </nav>
          </div>
        </div>
      </div>
    </div>

    <!-- Crear Cliente -->
    <div class="modal fade" id="modalNuevoCliente" tabindex="-1" aria-hidden="true" ref="modalNuevoCliente">
      <div class="modal-dialog">
        <div class="modal-content border-success shadow-sm">
          <div class="modal-header bg-success text-white">
            <h5 class="modal-title">Nuevo Cliente</h5>
            <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal" aria-label="Cerrar"></button>
          </div>
          <div class="modal-body">
            <div class="mb-2">
              <label class="form-label">Nombre</label>
              <input v-model="nuevoCliente.nombre" class="form-control" placeholder="Nombre..." />
            </div>
            <div class="mb-2">
              <label class="form-label">Apellido</label>
              <input v-model="nuevoCliente.apellido" class="form-control" placeholder="Apellido..." />
            </div>
            <div class="mb-2">
              <label class="form-label">Teléfono</label>
              <input v-model="nuevoCliente.telefono" class="form-control" placeholder="Opcional..." />
            </div>
            <div class="mb-3">
              <label class="form-label">Email</label>
              <input v-model="nuevoCliente.email" class="form-control" placeholder="Opcional..." />
            </div>
            <div class="text-end">
              <button class="btn btn-success" @click="crearClienteDesdeModal">💾 Crear y Seleccionar</button>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal Confirmar Venta -->
    <div class="modal fade" id="modalVentaExitosa" tabindex="-1" aria-hidden="true" ref="modalVentaExitosa">
      <div class="modal-dialog modal-dialog-centered modal-lg">
        <div class="modal-content border-success shadow">
          <div class="modal-header bg-success text-white">
            <h5 class="modal-title">✅ Venta realizada</h5>
            <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal" aria-label="Cerrar"></button>
          </div>
          <div class="modal-body text-center">
            <i class="bi bi-check-circle-fill text-success fs-1"></i>
            <p class="mt-3 fs-5">La venta se ha registrado exitosamente.</p>
            <p class="text-muted">Cliente: <strong>{{ clienteSeleccionado?.nombre }} {{ clienteSeleccionado?.apellido }}</strong>
            </p>
          </div>
          <div class="modal-footer">
            <RouterLink to="/ventas" class="btn btn-outline-primary">Ir al listado</RouterLink>
            <button class="btn btn-secondary" data-bs-dismiss="modal">Cerrar</button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
/* Quitar flechas de los inputs type="number" en Chrome, Safari, Edge, Opera */
input[type="number"]::-webkit-inner-spin-button,
input[type="number"]::-webkit-outer-spin-button {
  -webkit-appearance: none;
  margin: 0;
}

/* Quitar flechas en Firefox */
input[type="number"] {
  -moz-appearance: textfield;
}
</style>
