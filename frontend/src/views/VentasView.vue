<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { api, assetUrl, errorMessage } from '../api/http'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'
import EmptyState from '../components/EmptyState.vue'

const route = useRoute()
const toast = useToasts()

const ventas = ref([])
const totalVentas = ref(0)
const cargando = ref(true)
const filtros = reactive({
  dia: '', fechaDesde: '', fechaHasta: '', cliente: '', producto: '', page: 1, pageSize: 6
})

const categorias = ref([])
const categoriaSeleccionada = ref('')
const productosDisponibles = ref([])
const busquedaProducto = ref('')
const paginaProductos = ref(1)
const pageSizeProductos = ref(9)

const ventaEditando = ref(null)
const ventaSeleccionada = ref(null)
const ventaAEliminar = ref(null)
const cargandoGuardar = ref(false)
const cargandoEliminar = ref(false)

const modalEditarVenta = ref(null)
const modalProductos = ref(null)
const modalDetalles = ref(null)
const modalEliminarVenta = ref(null)

let debounceTimer = null

function mostrarExito(msg) { toast.success(msg) }
function mostrarError(msg) { toast.error(msg) }

const totalPaginas = computed(() => Math.ceil(totalVentas.value / filtros.pageSize) || 1)

const totalEditando = computed(() =>
  ventaEditando.value?.detalles.reduce(
    (sum, d) => sum + Number(d.precioUnitario || 0) * Number(d.cantidad || 0), 0
  ) || 0
)

const productosFiltrados = computed(() => {
  let filtrados = productosDisponibles.value
  const term = busquedaProducto.value.trim().toLowerCase()
  if (categoriaSeleccionada.value) {
    filtrados = filtrados.filter(p => p.categoriaId == categoriaSeleccionada.value)
  }
  if (term) filtrados = filtrados.filter(p => (p.nombre || '').toLowerCase().includes(term))
  return filtrados
})

const totalPaginasProductos = computed(() => Math.ceil(productosFiltrados.value.length / pageSizeProductos.value) || 1)

const productosFiltradosPaginados = computed(() => {
  const start = (paginaProductos.value - 1) * pageSizeProductos.value
  return productosFiltrados.value.slice(start, start + pageSizeProductos.value)
})

const metodosPago = [
  { value: 'Efectivo', label: 'Efectivo' },
  { value: 'MercadoPago', label: 'Mercado Pago' },
  { value: 'Tarjeta', label: 'Tarjeta' }
]

function money(valor) { return Number(valor || 0).toFixed(2) }

function metodoPagoLabel(metodo) {
  return metodosPago.find(m => m.value === metodo)?.label || metodo || 'Sin especificar'
}

function formatFecha(fecha) {
  const f = new Date(fecha)
  if (Number.isNaN(f.getTime())) return ''
  const fechaTexto = new Intl.DateTimeFormat('es-AR', { year: 'numeric', month: '2-digit', day: '2-digit' }).format(f)
  const horaTexto = new Intl.DateTimeFormat('es-AR', { hour: '2-digit', minute: '2-digit', hour12: false }).format(f)
  return `${fechaTexto} ${horaTexto}`
}

function showModal(el) {
  if (el && window.bootstrap) window.bootstrap.Modal.getOrCreateInstance(el).show()
}
function hideModal(el) {
  if (el && window.bootstrap) window.bootstrap.Modal.getInstance(el)?.hide()
}

// Los enlaces de Ganancias llegan con ?dia o ?fecha=...&rango=semana|mes.
function aplicarFiltrosDeUrl() {
  const q = route.query
  filtros.dia = ''
  filtros.fechaDesde = ''
  filtros.fechaHasta = ''

  if (q.dia !== undefined) {
    filtros.dia = typeof q.dia === 'string' && q.dia ? q.dia : new Date().toISOString().slice(0, 10)
  } else if (typeof q.fecha === 'string' && q.fecha) {
    filtros.fechaDesde = q.fecha
  } else if (typeof q.semana === 'string' && q.semana) {
    filtros.fechaDesde = q.semana
  } else if (typeof q.mes === 'string' && q.mes) {
    filtros.fechaDesde = q.mes
  }
  filtros.page = 1
}

async function cargarVentas() {
  cargando.value = true
  try {
    const params = {
      cliente: filtros.cliente || undefined,
      producto: filtros.producto || undefined,
      page: filtros.page,
      pageSize: filtros.pageSize
    }
    if (filtros.dia) params.dia = filtros.dia
    else {
      if (filtros.fechaDesde) params.fechaDesde = filtros.fechaDesde
      if (filtros.fechaHasta) params.fechaHasta = filtros.fechaHasta
    }

    const { data } = await api.get('/api/VentasApi/Filtradas', { params })
    ventas.value = data.ventas || []
    totalVentas.value = data.total || 0
  } catch (err) {
    console.error(err)
    mostrarError(`No se pudieron cargar las ventas. ${errorMessage(err)}`)
    ventas.value = []
    totalVentas.value = 0
  } finally {
    cargando.value = false
  }
}

function cambiarPagina(p) {
  if (p >= 1 && p <= totalPaginas.value) {
    filtros.page = p
    cargarVentas()
  }
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function debounceCargar() {
  clearTimeout(debounceTimer)
  debounceTimer = setTimeout(() => {
    filtros.page = 1
    cargarVentas()
  }, 400)
}

function resetFiltros() {
  Object.assign(filtros, {
    dia: '', fechaDesde: '', fechaHasta: '', cliente: '', producto: '', page: 1, pageSize: 6
  })
  cargarVentas()
}

function abrirModalDetalles(venta) {
  ventaSeleccionada.value = venta
  showModal(modalDetalles.value)
}

function cerrarModalDetalles() {
  hideModal(modalDetalles.value)
  ventaSeleccionada.value = null
}

function abrirModalEditar(venta) {
  ventaEditando.value = JSON.parse(JSON.stringify(venta))
  ventaEditando.value.detalles.forEach(d => {
    if (!d.productoId) {
      const prod = productosDisponibles.value.find(p => p.nombre === d.productoNombre)
      d.productoId = prod?.id || null
    }
  })
  showModal(modalEditarVenta.value)
}

function cerrarModalEditar() {
  hideModal(modalEditarVenta.value)
  ventaEditando.value = null
}

async function cargarProductosDisponibles() {
  try {
    const [prodRes, catRes] = await Promise.all([
      api.get('/api/ProductosApi/Filtrados', { params: { page: 1, pageSize: 1000 } }),
      api.get('/api/ProductosApi/Categorias')
    ])
    productosDisponibles.value = prodRes.data.productos || []
    categorias.value = catRes.data || []
  } catch (err) {
    console.error(err)
    mostrarError(`No se pudieron cargar los productos. ${errorMessage(err)}`)
  }
}

function abrirModalProductos() {
  paginaProductos.value = 1
  busquedaProducto.value = ''
  categoriaSeleccionada.value = ''
  showModal(modalProductos.value)
}

function cerrarModalProductos() {
  hideModal(modalProductos.value)
  busquedaProducto.value = ''
  paginaProductos.value = 1
  categoriaSeleccionada.value = ''
}

function agregarProductoDesdeModal(prod) {
  if (!ventaEditando.value) return
  const existente = ventaEditando.value.detalles.find(d => d.productoId === prod.id)
  if (existente) existente.cantidad++
  else {
    ventaEditando.value.detalles.push({
      productoId: prod.id,
      productoNombre: prod.nombre,
      cantidad: 1,
      precioUnitario: prod.precio,
      imagenUrl: prod.imagenUrl
    })
  }
  cerrarModalProductos()
}

function quitarProducto(idx) { ventaEditando.value.detalles.splice(idx, 1) }

async function guardarCambios() {
  if (!ventaEditando.value) return
  const errores = ventaEditando.value.detalles.filter(d => !d.productoId || !d.cantidad || d.cantidad < 1)
  if (errores.length > 0) {
    mostrarError('La cantidad mínima para cada producto debe ser 1.')
    return
  }

  cargandoGuardar.value = true
  try {
    const dto = {
      metodoPago: ventaEditando.value.metodoPago,
      detalles: ventaEditando.value.detalles.map(d => ({
        productoId: d.productoId,
        cantidad: d.cantidad,
        precioUnitario: d.precioUnitario
      }))
    }
    const { data } = await api.put(`/api/VentasApi/${ventaEditando.value.id}`, dto)
    mostrarExito(`Venta actualizada. Nuevo total: $${money(data?.total ?? totalEditando.value)}`)
    cerrarModalEditar()
    await cargarVentas()
  } catch (err) {
    console.error(err)
    mostrarError(`Error al actualizar la venta. ${errorMessage(err)}`)
  } finally {
    cargandoGuardar.value = false
  }
}

function borrarVenta(ventaId) {
  const venta = ventas.value.find(v => v.id === ventaId)
  ventaAEliminar.value = venta ? { ...venta } : { id: ventaId }
  showModal(modalEliminarVenta.value)
}

function cerrarModalEliminar() {
  hideModal(modalEliminarVenta.value)
  ventaAEliminar.value = null
}

async function confirmarEliminarVenta() {
  if (!ventaAEliminar.value) return
  cargandoEliminar.value = true
  try {
    await api.delete(`/api/VentasApi/${ventaAEliminar.value.id}`)
    mostrarExito('Venta eliminada correctamente.')
    cerrarModalEliminar()
    await cargarVentas()
  } catch (err) {
    console.error(err)
    mostrarError(`Error al eliminar la venta. ${errorMessage(err)}`)
  } finally {
    cargandoEliminar.value = false
  }
}

onMounted(() => {
  aplicarFiltrosDeUrl()
  cargarProductosDisponibles()
  cargarVentas()
})

watch(() => route.fullPath, () => {
  aplicarFiltrosDeUrl()
  cargarVentas()
})

onBeforeUnmount(() => clearTimeout(debounceTimer))
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Operaciones" title="Ventas" icon="bi bi-cart-check"
      subtitle="Registrá, consultá y mantené las ventas del negocio.">
      <template #actions>
        <RouterLink to="/ventas/nueva" class="btn btn-primary">
          <i class="bi bi-plus-lg me-1"></i> Nueva venta
        </RouterLink>
      </template>
    </PageHeader>

    <section class="panel">
      <h2 class="section-title">Filtros</h2>
      <div class="row g-3 mb-4">
        <div class="col-md-6 col-xl-3">
          <label class="form-label" for="filtroFechaDesde">Desde</label>
          <input id="filtroFechaDesde" v-model="filtros.fechaDesde" type="date" class="form-control"
            @input="filtros.dia = ''; debounceCargar()" />
        </div>
        <div class="col-md-6 col-xl-3">
          <label class="form-label" for="filtroFechaHasta">Hasta</label>
          <input id="filtroFechaHasta" v-model="filtros.fechaHasta" type="date" class="form-control"
            @input="filtros.dia = ''; debounceCargar()" />
        </div>
        <div class="col-md-6 col-xl-3">
          <label class="form-label" for="filtroCliente">Cliente</label>
          <div class="search-field">
            <i class="bi bi-search"></i>
            <input id="filtroCliente" v-model="filtros.cliente" type="search" class="form-control"
              placeholder="Nombre del cliente" @input="debounceCargar" />
          </div>
        </div>
        <div class="col-md-6 col-xl-3">
          <label class="form-label" for="filtroProducto">Producto</label>
          <div class="search-field">
            <i class="bi bi-search"></i>
            <input id="filtroProducto" v-model="filtros.producto" type="search" class="form-control"
              placeholder="Nombre del producto" @input="debounceCargar" />
          </div>
        </div>
        <div class="col-12 d-flex justify-content-end">
          <button type="button" class="btn btn-sm btn-outline-secondary" @click="resetFiltros">
            <i class="bi bi-arrow-counterclockwise me-1"></i> Limpiar filtros
          </button>
        </div>
      </div>

      <div v-if="cargando" class="text-center py-5" role="status">
        <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
        <p class="text-muted mt-3 mb-0">Cargando ventas...</p>
      </div>

      <EmptyState v-else-if="!ventas.length" icon="bi-cart-x" title="No hay ventas"
        text="No encontramos ventas con los filtros seleccionados." />

      <div v-else class="row g-4">
        <div v-for="venta in ventas" :key="venta.id" class="col-12">
          <article class="card card-hover">
            <div class="card-body p-3 p-md-4">
              <div class="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-3">
                <div>
                  <div class="d-flex flex-wrap align-items-center gap-2 mb-1">
                    <span class="badge-soft">Venta #{{ venta.id }}</span>
                    <span class="text-muted small">{{ formatFecha(venta.fecha) }}</span>
                    <span class="badge-soft"><i class="bi bi-credit-card me-1"></i>{{ metodoPagoLabel(venta.metodoPago) }}</span>
                  </div>
                  <div class="fw-semibold"><i class="bi bi-person me-1 text-muted"></i>{{ venta.clienteNombre }}</div>
                </div>
                <div class="text-md-end">
                  <div class="amount fs-4">${{ money(venta.total) }}</div>
                  <div class="d-flex gap-2 justify-content-md-end mt-2">
                    <button type="button" class="btn btn-sm btn-outline-primary" @click="abrirModalEditar(venta)">
                      <i class="bi bi-pencil me-1"></i> Editar
                    </button>
                    <button type="button" class="btn btn-sm btn-outline-danger" @click="borrarVenta(venta.id)">
                      <i class="bi bi-trash me-1"></i> Eliminar
                    </button>
                  </div>
                </div>
              </div>

              <div class="table-responsive rounded-3 border">
                <table class="table table-sm mb-0 align-middle">
                  <thead>
                    <tr>
                      <th>Producto</th>
                      <th class="text-center">Cantidad</th>
                      <th class="text-end">Precio unit.</th>
                      <th class="text-end">Subtotal</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="detalle in venta.detalles.slice(0, 4)" :key="detalle.productoId">
                      <td>
                        <div class="d-flex align-items-center gap-2">
                          <img :src="assetUrl(detalle.imagenUrl)" alt="" class="thumb-sm" />
                          <span>{{ detalle.productoNombre }}</span>
                        </div>
                      </td>
                      <td class="text-center">{{ detalle.cantidad }}</td>
                      <td class="text-end">${{ money(detalle.precioUnitario) }}</td>
                      <td class="text-end amount">${{ money(detalle.precioUnitario * detalle.cantidad) }}</td>
                    </tr>
                  </tbody>
                </table>
              </div>
              <button v-if="venta.detalles.length > 4" type="button" class="btn btn-link btn-sm mt-2 p-0"
                @click="abrirModalDetalles(venta)">
                Ver los {{ venta.detalles.length }} productos
              </button>
            </div>
          </article>
        </div>
      </div>

      <nav v-if="totalVentas > 0" aria-label="Paginación de ventas" class="mt-4 d-flex justify-content-center">
        <ul class="pagination flex-wrap">
          <li class="page-item" :class="{ disabled: filtros.page === 1 }">
            <button class="page-link" type="button" @click="cambiarPagina(filtros.page - 1)">Anterior</button>
          </li>
          <li v-for="p in totalPaginas" :key="p" class="page-item" :class="{ active: p === filtros.page }">
            <button class="page-link" type="button" @click="cambiarPagina(p)">{{ p }}</button>
          </li>
          <li class="page-item" :class="{ disabled: filtros.page === totalPaginas }">
            <button class="page-link" type="button" @click="cambiarPagina(filtros.page + 1)">Siguiente</button>
          </li>
        </ul>
      </nav>
    </section>

    <!-- Editar venta -->
    <div ref="modalEditarVenta" class="modal fade" tabindex="-1" aria-labelledby="modalEditarVentaLabel" aria-hidden="true">
      <div class="modal-dialog modal-lg modal-dialog-scrollable">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalEditarVentaLabel" class="modal-title"><i class="bi bi-pencil me-2"></i>Editar venta #{{ ventaEditando?.id }}</h5>
            <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModalEditar"></button>
          </div>
          <div v-if="ventaEditando" class="modal-body">
            <div class="d-flex flex-wrap gap-3 mb-3 text-muted small">
              <span><i class="bi bi-person me-1"></i>{{ ventaEditando.clienteNombre }}</span>
              <span><i class="bi bi-calendar3 me-1"></i>{{ formatFecha(ventaEditando.fecha) }}</span>
            </div>
            <div class="row g-3 align-items-end mb-3">
              <div class="col-sm-6 col-md-4">
                <label class="form-label" for="editarMetodoPago">Método de pago</label>
                <select id="editarMetodoPago" v-model="ventaEditando.metodoPago" class="form-select">
                  <option v-for="metodo in metodosPago" :key="metodo.value" :value="metodo.value">
                    {{ metodo.label }}
                  </option>
                </select>
              </div>
              <div class="col-sm-6 col-md-auto">
                <button type="button" class="btn btn-sm btn-outline-primary" @click="abrirModalProductos">
                  <i class="bi bi-plus-lg me-1"></i> Agregar producto
                </button>
              </div>
            </div>

            <div class="table-responsive rounded-3 border">
              <table class="table table-bordered align-middle mb-0">
                <thead>
                  <tr>
                    <th>Producto</th>
                    <th class="col-qty">Cantidad</th>
                    <th class="text-end">Precio unit.</th>
                    <th class="text-end">Subtotal</th>
                    <th class="col-action"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="(detalle, idx) in ventaEditando.detalles" :key="detalle.productoId">
                    <td>{{ detalle.productoNombre }}</td>
                    <td>
                      <div class="input-group input-group-sm no-spinners">
                        <button class="btn btn-outline-secondary" type="button" aria-label="Disminuir"
                          @click="detalle.cantidad = Math.max(1, detalle.cantidad - 1)">−</button>
                        <input v-model.number="detalle.cantidad" type="number" class="form-control text-center" min="1" />
                        <button class="btn btn-outline-secondary" type="button" aria-label="Aumentar"
                          @click="detalle.cantidad++">+</button>
                      </div>
                    </td>
                    <td class="text-end">${{ money(detalle.precioUnitario) }}</td>
                    <td class="text-end">${{ money(detalle.precioUnitario * detalle.cantidad) }}</td>
                    <td>
                      <button type="button" class="btn btn-sm btn-outline-danger" aria-label="Quitar producto"
                        @click="quitarProducto(idx)"><i class="bi bi-x-lg"></i></button>
                    </td>
                  </tr>
                </tbody>
                <tfoot>
                  <tr>
                    <th colspan="3" class="text-end">Total</th>
                    <th class="text-end amount">${{ money(totalEditando) }}</th>
                    <th></th>
                  </tr>
                </tfoot>
              </table>
            </div>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" @click="cerrarModalEditar">Cancelar</button>
            <button type="button" class="btn btn-primary" :disabled="cargandoGuardar" @click="guardarCambios">
              <span v-if="cargandoGuardar" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
              Guardar cambios
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- Productos disponibles -->
    <div ref="modalProductos" class="modal fade" tabindex="-1" aria-labelledby="modalProductosLabel" aria-hidden="true">
      <div class="modal-dialog modal-xl modal-dialog-scrollable">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalProductosLabel" class="modal-title"><i class="bi bi-box-seam me-2"></i>Productos disponibles</h5>
            <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModalProductos"></button>
          </div>
          <div class="modal-body">
            <div class="row g-2 mb-3">
              <div class="col-md-8">
                <div class="search-field">
                  <i class="bi bi-search"></i>
                  <input v-model="busquedaProducto" type="search" class="form-control" placeholder="Buscar producto..."
                    aria-label="Buscar producto" />
                </div>
              </div>
              <div class="col-md-4">
                <select v-model="categoriaSeleccionada" class="form-select" aria-label="Filtrar por categoría">
                  <option value="">Todas las categorías</option>
                  <option v-for="cat in categorias" :key="cat.id" :value="cat.id">{{ cat.nombre }}</option>
                </select>
              </div>
            </div>

            <div v-if="!productosFiltradosPaginados.length" class="py-4 text-center text-muted">No hay productos para mostrar.</div>
            <div v-else class="row row-cols-1 row-cols-md-3 g-3">
              <div v-for="prod in productosFiltradosPaginados" :key="prod.id" class="col">
                <article class="card h-100">
                  <img :src="assetUrl(prod.imagenUrl)" class="card-img-top product-image" alt="" />
                  <div class="card-body d-flex flex-column">
                    <h3 class="card-title h6">{{ prod.nombre }}</h3>
                    <p class="card-text small mb-1">Precio: ${{ money(prod.precio) }}</p>
                    <p class="text-muted small mb-2">Stock: {{ prod.stock }}</p>
                    <button type="button" class="btn btn-sm btn-outline-primary mt-auto" @click="agregarProductoDesdeModal(prod)">
                      Agregar
                    </button>
                  </div>
                </article>
              </div>
            </div>

            <nav v-if="totalPaginasProductos > 1" aria-label="Paginación de productos" class="mt-3">
              <ul class="pagination justify-content-center flex-wrap mb-0">
                <li class="page-item" :class="{ disabled: paginaProductos === 1 }">
                  <button class="page-link" type="button" @click="paginaProductos = Math.max(1, paginaProductos - 1)">Anterior</button>
                </li>
                <li v-for="p in totalPaginasProductos" :key="p" class="page-item" :class="{ active: p === paginaProductos }">
                  <button class="page-link" type="button" @click="paginaProductos = p">{{ p }}</button>
                </li>
                <li class="page-item" :class="{ disabled: paginaProductos === totalPaginasProductos }">
                  <button class="page-link" type="button" @click="paginaProductos = Math.min(totalPaginasProductos, paginaProductos + 1)">Siguiente</button>
                </li>
              </ul>
            </nav>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" @click="cerrarModalProductos">Cerrar</button>
          </div>
        </div>
      </div>
    </div>

    <!-- Detalles -->
    <div ref="modalDetalles" class="modal fade" tabindex="-1" aria-labelledby="modalDetallesLabel" aria-hidden="true">
      <div class="modal-dialog modal-lg modal-dialog-scrollable">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalDetallesLabel" class="modal-title"><i class="bi bi-list-check me-2"></i>Productos de la venta #{{ ventaSeleccionada?.id }}</h5>
            <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModalDetalles"></button>
          </div>
          <div v-if="ventaSeleccionada" class="modal-body">
            <p class="text-muted small">
              <i class="bi bi-person me-1"></i>{{ ventaSeleccionada.clienteNombre }} ·
              <i class="bi bi-calendar3 ms-2 me-1"></i>{{ formatFecha(ventaSeleccionada.fecha) }} ·
              <i class="bi bi-credit-card ms-2 me-1"></i>{{ metodoPagoLabel(ventaSeleccionada.metodoPago) }}
            </p>
            <div class="table-responsive rounded-3 border">
              <table class="table table-sm mb-0 align-middle">
                <thead>
                  <tr>
                    <th>Producto</th>
                    <th class="text-center">Cantidad</th>
                    <th class="text-end">Precio unit.</th>
                    <th class="text-end">Subtotal</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="detalle in ventaSeleccionada.detalles" :key="detalle.productoId">
                    <td>{{ detalle.productoNombre }}</td>
                    <td class="text-center">{{ detalle.cantidad }}</td>
                    <td class="text-end">${{ money(detalle.precioUnitario) }}</td>
                    <td class="text-end amount">${{ money(detalle.precioUnitario * detalle.cantidad) }}</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" @click="cerrarModalDetalles">Cerrar</button>
          </div>
        </div>
      </div>
    </div>

    <!-- Eliminar -->
    <div ref="modalEliminarVenta" class="modal fade" tabindex="-1" aria-labelledby="modalEliminarVentaLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalEliminarVentaLabel" class="modal-title text-danger">
              <i class="bi bi-exclamation-triangle me-2"></i> Confirmar eliminación
            </h5>
            <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModalEliminar"></button>
          </div>
          <div class="modal-body">
            <p class="mb-1">¿Estás seguro de eliminar la venta <strong>#{{ ventaAEliminar?.id }}</strong>?</p>
            <p class="text-muted small mb-0">Esta acción no se puede deshacer y el stock de los productos volverá a sumarse.</p>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" @click="cerrarModalEliminar">Cancelar</button>
            <button type="button" class="btn btn-danger" :disabled="cargandoEliminar" @click="confirmarEliminarVenta">
              <span v-if="cargandoEliminar" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
              Eliminar
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
