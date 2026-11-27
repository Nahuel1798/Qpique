<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { api, assetUrl, errorMessage } from '../api/http'

const route = useRoute()

const ventas = ref([])
const totalVentas = ref(0)
const cargando = ref(true)
const filtros = reactive({
  dia: '',
  fechaDesde: '',
  fechaHasta: '',
  cliente: '',
  producto: '',
  page: 1,
  pageSize: 6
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
const exitoMensaje = ref('')
const errorMensaje = ref('')

const modalEditarVenta = ref(null)
const modalProductos = ref(null)
const modalDetalles = ref(null)
const modalEliminarVenta = ref(null)

let debounceTimer = null
let exitoTimer = null
let errorTimer = null

const totalPaginas = computed(() => Math.ceil(totalVentas.value / filtros.pageSize) || 1)

const totalEditando = computed(
  () =>
    ventaEditando.value?.detalles.reduce(
      (sum, d) => sum + Number(d.precioUnitario || 0) * Number(d.cantidad || 0),
      0
    ) || 0
)

const productosFiltrados = computed(() => {
  let filtrados = productosDisponibles.value
  const term = busquedaProducto.value.trim().toLowerCase()

  if (categoriaSeleccionada.value) {
    filtrados = filtrados.filter((p) => p.categoriaId == categoriaSeleccionada.value)
  }
  if (term) {
    filtrados = filtrados.filter((p) => (p.nombre || '').toLowerCase().includes(term))
  }
  return filtrados
})

const totalPaginasProductos = computed(
  () => Math.ceil(productosFiltrados.value.length / pageSizeProductos.value) || 1
)

const productosFiltradosPaginados = computed(() => {
  const start = (paginaProductos.value - 1) * pageSizeProductos.value
  return productosFiltrados.value.slice(start, start + pageSizeProductos.value)
})

function money(valor) {
  return Number(valor || 0).toFixed(2)
}

function formatFecha(fecha) {
  const f = new Date(fecha)
  if (Number.isNaN(f.getTime())) return ''
  const fechaTexto = new Intl.DateTimeFormat('es-AR', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit'
  }).format(f)
  const horaTexto = new Intl.DateTimeFormat('es-AR', {
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  }).format(f)
  return `${fechaTexto} ${horaTexto}`
}

function mostrarExito(msg) {
  exitoMensaje.value = msg
  clearTimeout(exitoTimer)
  exitoTimer = setTimeout(() => (exitoMensaje.value = ''), 4000)
}

function mostrarError(msg) {
  errorMensaje.value = msg
  clearTimeout(errorTimer)
  errorTimer = setTimeout(() => (errorMensaje.value = ''), 5000)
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

    if (filtros.dia) {
      params.dia = filtros.dia
    } else {
      if (filtros.fechaDesde) params.fechaDesde = filtros.fechaDesde
      if (filtros.fechaHasta) params.fechaHasta = filtros.fechaHasta
    }

    const { data } = await api.get('/api/VentasApi/Filtradas', { params })
    ventas.value = data.ventas || []
    totalVentas.value = data.total || 0
  } catch (err) {
    console.error(err)
    mostrarError(`❌ No se pudieron cargar las ventas. ${errorMessage(err)}`)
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
    dia: '',
    fechaDesde: '',
    fechaHasta: '',
    cliente: '',
    producto: '',
    page: 1,
    pageSize: 6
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
  ventaEditando.value.detalles.forEach((d) => {
    if (!d.productoId) {
      const prod = productosDisponibles.value.find((p) => p.nombre === d.productoNombre)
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
    mostrarError(`❌ No se pudieron cargar los productos. ${errorMessage(err)}`)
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

  const existente = ventaEditando.value.detalles.find((d) => d.productoId === prod.id)
  if (existente) {
    existente.cantidad++
  } else {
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

function quitarProducto(idx) {
  ventaEditando.value.detalles.splice(idx, 1)
}

async function guardarCambios() {
  if (!ventaEditando.value) return

  const errores = ventaEditando.value.detalles.filter(
    (d) => !d.productoId || !d.cantidad || d.cantidad < 1
  )
  if (errores.length > 0) {
    mostrarError('⚠️ La cantidad mínima para cada producto debe ser 1.')
    return
  }

  cargandoGuardar.value = true
  try {
    const dto = {
      detalles: ventaEditando.value.detalles.map((d) => ({
        productoId: d.productoId,
        cantidad: d.cantidad,
        precioUnitario: d.precioUnitario
      }))
    }
    const { data } = await api.put(`/api/VentasApi/${ventaEditando.value.id}`, dto)
    mostrarExito(`✅ Venta actualizada. Total nuevo: $${money(data?.total ?? totalEditando.value)}`)
    cerrarModalEditar()
    await cargarVentas()
  } catch (err) {
    console.error(err)
    mostrarError(`❌ Error al actualizar la venta. ${errorMessage(err)}`)
  } finally {
    cargandoGuardar.value = false
  }
}

function borrarVenta(ventaId) {
  const venta = ventas.value.find((v) => v.id === ventaId)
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
    mostrarExito('✅ Venta eliminada correctamente.')
    cerrarModalEliminar()
    await cargarVentas()
  } catch (err) {
    console.error(err)
    mostrarError(`❌ Error al eliminar la venta. ${errorMessage(err)}`)
  } finally {
    cargandoEliminar.value = false
  }
}

onMounted(() => {
  aplicarFiltrosDeUrl()
  cargarProductosDisponibles()
  cargarVentas()
})

watch(
  () => route.fullPath,
  () => {
    aplicarFiltrosDeUrl()
    cargarVentas()
  }
)

onBeforeUnmount(() => {
  clearTimeout(debounceTimer)
  clearTimeout(exitoTimer)
  clearTimeout(errorTimer)
})
</script>

<template>
  <div class="container-fluid py-4">
    <!-- Notificaciones -->
    <div class="toast-container position-fixed top-0 end-0 p-3" style="z-index: 1080;">
      <div class="toast align-items-center text-bg-danger border-0 show" role="alert" v-if="errorMensaje">
        <div class="d-flex">
          <div class="toast-body">{{ errorMensaje }}</div>
          <button type="button" class="btn-close btn-close-white me-2 m-auto" @click="errorMensaje = ''"></button>
        </div>
      </div>
      <div class="toast align-items-center text-bg-success border-0 show" role="alert" v-if="exitoMensaje">
        <div class="d-flex">
          <div class="toast-body">{{ exitoMensaje }}</div>
          <button type="button" class="btn-close btn-close-white me-2 m-auto" @click="exitoMensaje = ''"></button>
        </div>
      </div>
    </div>

    <div class="contenido-glass">
      <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
        <h2 class="mb-0"><i class="bi bi-cart-check me-2"></i> Administrar Ventas</h2>
        <RouterLink to="/ventas/nueva" class="btn btn-success">
          <i class="bi bi-plus-circle me-1"></i> Nueva Venta
        </RouterLink>
      </div>

      <!-- Filtros -->
      <div class="row g-3 mb-4">
        <div class="col-md-3">
          <label for="filtroFechaDesde" class="form-label">Fecha Desde</label>
          <input id="filtroFechaDesde" type="date" v-model="filtros.fechaDesde"
            @input="filtros.dia = ''; debounceCargar()" class="form-control" />
        </div>
        <div class="col-md-3">
          <label for="filtroFechaHasta" class="form-label">Fecha Hasta</label>
          <input id="filtroFechaHasta" type="date" v-model="filtros.fechaHasta"
            @input="filtros.dia = ''; debounceCargar()" class="form-control" />
        </div>
        <div class="col-md-3">
          <label for="filtroCliente" class="form-label">Cliente</label>
          <input id="filtroCliente" type="text" v-model="filtros.cliente" @input="debounceCargar" placeholder="Nombre cliente"
            class="form-control" />
        </div>
        <div class="col-md-3">
          <label for="filtroProducto" class="form-label">Producto</label>
          <input id="filtroProducto" type="text" v-model="filtros.producto" @input="debounceCargar" placeholder="Nombre producto"
            class="form-control" />
        </div>
        <div class="col-md-3 d-flex align-items-end">
          <button class="btn btn-secondary w-100" @click="resetFiltros">Limpiar filtros</button>
        </div>
      </div>

      <div v-if="cargando" class="text-center my-5">
        <div class="spinner-border text-primary" role="status">
          <span class="visually-hidden">Cargando...</span>
        </div>
      </div>

      <!-- Lista ventas -->
      <div v-else-if="ventas.length === 0" class="text-center my-5">
        <p>No se encontraron ventas.</p>
      </div>

      <div class="row row-cols-1 row-cols-md-2 g-4" v-else>
        <div class="col" v-for="venta in ventas" :key="venta.id">
          <div class="card shadow-sm card-venta">
            <div class="card-header d-flex justify-content-between align-items-center">
              <div>
                <strong>Venta: {{ venta.id }}</strong><br />
                <small>{{ formatFecha(venta.fecha) }}</small><br />
                <small>Cliente: {{ venta.clienteNombre }}</small>
              </div>
              <div class="text-end d-flex flex-column align-items-end gap-2">
                <h5 class="text-primary mb-2">${{ money(venta.total) }}</h5>
                <div class="d-flex flex-wrap gap-2 mt-2">
                  <button class="btn btn-sm btn-outline-primary" @click="abrirModalEditar(venta)" aria-label="Editar venta">
                    <i class="bi bi-pencil"></i> Editar
                  </button>
                  <button class="btn btn-sm btn-outline-danger" @click="borrarVenta(venta.id)" aria-label="Eliminar venta">
                    <i class="bi bi-trash"></i> Eliminar
                  </button>
                </div>
              </div>
            </div>
            <div class="card-body p-3">
              <h6>Detalles:</h6>
              <table class="table table-sm table-bordered mb-0 tabla-productos">
                <thead>
                  <tr>
                    <th>Imagen</th>
                    <th>Producto</th>
                    <th class="text-center" style="width: 70px;">Cantidad</th>
                    <th class="text-end" style="width: 100px;">Precio Unit.</th>
                    <th class="text-end" style="width: 100px;">Subtotal</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="detalle in venta.detalles.slice(0, 4)" :key="detalle.productoId">
                    <td class="text-center">
                      <img :src="assetUrl(detalle.imagenUrl)" alt="Imagen"
                        style="width: 60px; height: 60px; object-fit: cover; border-radius: 0.25rem; border: 1px solid #ccc;" />
                    </td>
                    <td>{{ detalle.productoNombre }}</td>
                    <td class="text-center">{{ detalle.cantidad }}</td>
                    <td class="text-end">${{ money(detalle.precioUnitario) }}</td>
                    <td class="text-end">${{ money(detalle.precioUnitario * detalle.cantidad) }}</td>
                  </tr>
                </tbody>
              </table>
              <div v-if="venta.detalles.length > 4" class="text-center mt-2">
                <button class="btn btn-link btn-sm" @click="abrirModalDetalles(venta)">Ver más productos</button>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- Paginacion -->
      <nav aria-label="Paginación" class="mt-4">
        <ul class="pagination justify-content-center">
          <li class="page-item" :class="{ disabled: filtros.page === 1 }">
            <a class="page-link" href="#" @click.prevent="cambiarPagina(filtros.page - 1)">Anterior</a>
          </li>
          <li class="page-item" v-for="p in totalPaginas" :key="p" :class="{ active: p === filtros.page }">
            <a class="page-link" href="#" @click.prevent="cambiarPagina(p)">{{ p }}</a>
          </li>
          <li class="page-item" :class="{ disabled: filtros.page === totalPaginas }">
            <a class="page-link" href="#" @click.prevent="cambiarPagina(filtros.page + 1)">Siguiente</a>
          </li>
        </ul>
      </nav>
    </div>

    <!-- Modal Editar -->
    <div class="modal fade" id="modalEditarVenta" tabindex="-1" aria-labelledby="modalEditarVentaLabel" aria-hidden="true"
      ref="modalEditarVenta">
      <div class="modal-dialog modal-lg modal-dialog-scrollable">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title" id="modalEditarVentaLabel">Editar Venta #{{ ventaEditando?.id }}</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"
              @click="ventaEditando = null"></button>
          </div>
          <div class="modal-body" v-if="ventaEditando">
            <p><strong>Cliente:</strong> {{ ventaEditando.clienteNombre }}</p>
            <p><strong>Fecha:</strong> {{ formatFecha(ventaEditando.fecha) }}</p>

            <button class="btn btn-sm btn-primary mb-3" @click="abrirModalProductos">Agregar Producto</button>

            <table class="table table-bordered align-middle">
              <thead>
                <tr>
                  <th>Imagen</th>
                  <th>Producto</th>
                  <th style="width:120px;">Cantidad</th>
                  <th>Precio Unitario</th>
                  <th>Subtotal</th>
                  <th style="width: 40px;"></th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="(detalle, idx) in ventaEditando.detalles" :key="detalle.productoId">
                  <td>
                    <img :src="assetUrl(detalle.imagenUrl)" alt="Imagen del producto" class="img-fluid"
                      style="max-width: 80px; height: 60px; object-fit: cover; border-radius: 0.25rem; border: 1px solid #ccc;" />
                  </td>
                  <td>{{ detalle.productoNombre }}</td>
                  <td>
                    <div class="input-group">
                      <button class="btn btn-outline-secondary btn-sm" type="button"
                        @click="detalle.cantidad = Math.max(1, detalle.cantidad - 1)">−</button>
                      <input type="number" v-model.number="detalle.cantidad" min="1" class="form-control text-center"
                        style="max-width: 60px;" />
                      <button class="btn btn-outline-secondary btn-sm" type="button" @click="detalle.cantidad++">+</button>
                    </div>
                  </td>
                  <td>${{ money(detalle.precioUnitario) }}</td>
                  <td>${{ money(detalle.precioUnitario * detalle.cantidad) }}</td>
                  <td>
                    <button class="btn btn-sm btn-danger" @click="quitarProducto(idx)">✖</button>
                  </td>
                </tr>
              </tbody>
              <tfoot>
                <tr>
                  <th colspan="3" class="text-end">Total</th>
                  <th>${{ money(totalEditando) }}</th>
                  <th></th>
                </tr>
              </tfoot>
            </table>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" data-bs-dismiss="modal" @click="ventaEditando = null">Cancelar</button>
            <button class="btn btn-primary" @click="guardarCambios" :disabled="cargandoGuardar">
              {{ cargandoGuardar ? 'Guardando...' : 'Guardar Cambios' }}
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal Productos -->
    <div class="modal fade" id="modalProductos" tabindex="-1" aria-labelledby="modalProductosLabel" aria-hidden="true"
      ref="modalProductos">
      <div class="modal-dialog modal-dialog-scrollable modal-xl">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title" id="modalProductosLabel">Productos Disponibles</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"
              @click="cerrarModalProductos"></button>
          </div>
          <div class="modal-body">
            <div class="row g-2 mb-3">
              <div class="col-md-8">
                <input type="text" v-model="busquedaProducto" placeholder="Buscar producto..." class="form-control" />
              </div>
              <div class="col-md-4">
                <select v-model="categoriaSeleccionada" class="form-select">
                  <option value="">Todas las categorías</option>
                  <option v-for="cat in categorias" :key="cat.id" :value="cat.id">{{ cat.nombre }}</option>
                </select>
              </div>
            </div>

            <div class="row row-cols-1 row-cols-md-3 g-3">
              <div class="col" v-for="prod in productosFiltradosPaginados" :key="prod.id">
                <div class="card h-100 shadow-sm">
                  <img :src="assetUrl(prod.imagenUrl)" class="card-img-top" alt="Imagen producto"
                    style="object-fit: contain; max-height: 180px;" />
                  <div class="card-body d-flex flex-column">
                    <h6 class="card-title">{{ prod.nombre }}</h6>
                    <p class="card-text mb-1">Precio: ${{ money(prod.precio) }}</p>
                    <p class="card-text mb-2">Stock: {{ prod.stock }}</p>
                    <button class="btn btn-sm btn-success mt-auto" @click="agregarProductoDesdeModal(prod)">Agregar</button>
                  </div>
                </div>
              </div>
            </div>

            <nav aria-label="Paginación productos" class="mt-3">
              <ul class="pagination justify-content-center mb-0">
                <li class="page-item" :class="{ disabled: paginaProductos === 1 }">
                  <a class="page-link" href="#" @click.prevent="paginaProductos--">Anterior</a>
                </li>
                <li class="page-item" v-for="p in totalPaginasProductos" :key="p"
                  :class="{ active: p === paginaProductos }">
                  <a class="page-link" href="#" @click.prevent="paginaProductos = p">{{ p }}</a>
                </li>
                <li class="page-item" :class="{ disabled: paginaProductos === totalPaginasProductos }">
                  <a class="page-link" href="#" @click.prevent="paginaProductos++">Siguiente</a>
                </li>
              </ul>
            </nav>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" data-bs-dismiss="modal" @click="cerrarModalProductos">Cerrar</button>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal de Detalles -->
    <div class="modal fade" id="modalDetalles" tabindex="-1" aria-labelledby="modalDetallesLabel" aria-hidden="true"
      ref="modalDetalles">
      <div class="modal-dialog modal-lg modal-dialog-scrollable">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">Productos de la Venta #{{ ventaSeleccionada?.id }}</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"
              @click="ventaSeleccionada = null"></button>
          </div>
          <div class="modal-body" v-if="ventaSeleccionada">
            <p><strong>Cliente:</strong> {{ ventaSeleccionada.clienteNombre }}</p>
            <p><strong>Fecha:</strong> {{ formatFecha(ventaSeleccionada.fecha) }}</p>

            <table class="table table-sm table-bordered">
              <thead>
                <tr>
                  <th>Imagen</th>
                  <th>Producto</th>
                  <th class="text-center" style="width: 70px;">Cantidad</th>
                  <th class="text-end" style="width: 100px;">Precio Unit.</th>
                  <th class="text-end" style="width: 100px;">Subtotal</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="detalle in ventaSeleccionada.detalles" :key="detalle.productoId">
                  <td class="text-center">
                    <img :src="assetUrl(detalle.imagenUrl)" alt="Imagen"
                      style="width: 60px; height: 60px; object-fit: cover; border-radius: 0.25rem; border: 1px solid #ccc;" />
                  </td>
                  <td>{{ detalle.productoNombre }}</td>
                  <td class="text-center">{{ detalle.cantidad }}</td>
                  <td class="text-end">${{ money(detalle.precioUnitario) }}</td>
                  <td class="text-end">${{ money(detalle.precioUnitario * detalle.cantidad) }}</td>
                </tr>
              </tbody>
            </table>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" data-bs-dismiss="modal" @click="ventaSeleccionada = null">Cerrar</button>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal eliminacion -->
    <div class="modal fade" id="modalEliminarVenta" tabindex="-1" aria-labelledby="modalEliminarVentaLabel" aria-hidden="true"
      ref="modalEliminarVenta">
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header bg-danger text-white">
            <h5 class="modal-title" id="modalEliminarVentaLabel">Confirmar eliminación</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"
              @click="ventaAEliminar = null"></button>
          </div>
          <div class="modal-body">
            <p>¿Estás seguro que deseas eliminar la venta <strong>#{{ ventaAEliminar?.id }}</strong>?</p>
            <p class="mb-0"><small>Esta acción no se puede deshacer.</small></p>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" data-bs-dismiss="modal" @click="ventaAEliminar = null">Cancelar</button>
            <button class="btn btn-danger" @click="confirmarEliminarVenta" :disabled="cargandoEliminar">
              <span v-if="cargandoEliminar" class="spinner-border spinner-border-sm"></span>
              Eliminar
            </button>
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

.card-venta {
  height: 100%;
  display: flex;
  flex-direction: column;
}

.card-venta .card-body {
  flex-grow: 1;
}
</style>
