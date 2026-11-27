<script setup>
import { computed, onMounted, onUnmounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api, errorMessage, assetUrl } from '../api/http'
import { auth } from '../stores/auth'

const router = useRouter()

const productoAEliminar = ref(null)
const productoEditando = reactive({ id: null, nombre: '', descripcion: '', precio: 0, stock: 0, categoriaId: '', imagenUrl: '' })
const categorias = ref([])
const productos = ref([])
const filtros = reactive({ categoriaId: null, nombre: '', page: 1, pageSize: 6 })
const totalProductos = ref(0)
const productosSeleccionados = ref([])
const cargandoProductos = ref(false)
const guardandoProducto = ref(false)

const errorMensaje = ref('')
const exitoMensaje = ref('')
let timerError = null
let timerExito = null
let debounceTimer = null

const modalCarrito = ref(null)
const modalEliminar = ref(null)
const modalEditar = ref(null)
const inputImagen = ref(null)
let instanciaCarrito = null
let instanciaEliminar = null
let instanciaEditar = null

const totalPaginas = computed(() => Math.ceil(totalProductos.value / filtros.pageSize))
const totalVenta = computed(() =>
  productosSeleccionados.value.reduce((acc, item) => acc + Number(item.precio) * Number(item.cantidad), 0)
)
const estaLogueado = computed(() => auth.isAuthenticated.value)
const esAdmin = computed(() => auth.hasRole('Administrador'))

function mostrarError(mensaje) {
  clearTimeout(timerError)
  errorMensaje.value = mensaje
  timerError = setTimeout(() => (errorMensaje.value = ''), 5000)
}

function mostrarExito(mensaje) {
  clearTimeout(timerExito)
  exitoMensaje.value = mensaje
  timerExito = setTimeout(() => (exitoMensaje.value = ''), 4000)
}

function formatoPrecio(valor) {
  return `$${Number(valor || 0).toFixed(2)}`
}

function imagenProducto(url) {
  return assetUrl(url || '/img/no-image.png')
}

function guardarFiltrosEnSession() {
  sessionStorage.setItem('filtrosProductos', JSON.stringify(filtros))
}

function cargarFiltrosDesdeSession() {
  const guardado = sessionStorage.getItem('filtrosProductos')
  if (!guardado) return
  try {
    const data = JSON.parse(guardado)
    filtros.categoriaId = data.categoriaId ?? null
    filtros.nombre = data.nombre || ''
    filtros.page = data.page || 1
  } catch {
    sessionStorage.removeItem('filtrosProductos')
  }
}

async function cargarCategorias() {
  try {
    const { data } = await api.get('/api/ProductosApi/Categorias')
    categorias.value = data || []
  } catch (err) {
    mostrarError(errorMessage(err))
  }
}

async function cargarProductos() {
  guardarFiltrosEnSession()
  cargandoProductos.value = true
  try {
    const { data } = await api.get('/api/ProductosApi/Filtrados', { params: { ...filtros } })
    productos.value = data.productos || []
    totalProductos.value = data.total || 0
  } catch (err) {
    mostrarError(errorMessage(err))
  } finally {
    cargandoProductos.value = false
  }
}

function cambiarCategoria(id) {
  filtros.categoriaId = id
  filtros.page = 1
  cargarProductos()
}

function cambiarPagina(pagina) {
  if (pagina < 1 || pagina > totalPaginas.value) return
  filtros.page = pagina
  cargarProductos()
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function cargarProductosDebounce() {
  clearTimeout(debounceTimer)
  debounceTimer = setTimeout(() => {
    filtros.page = 1
    cargarProductos()
  }, 400)
}

function guardarSession() {
  sessionStorage.setItem('productosVenta', JSON.stringify(productosSeleccionados.value))
}

function cargarSession() {
  const data = sessionStorage.getItem('productosVenta')
  if (!data) return
  try {
    const items = JSON.parse(data)
    if (Array.isArray(items)) productosSeleccionados.value = items
  } catch {
    sessionStorage.removeItem('productosVenta')
  }
}

function toggleSeleccion(producto) {
  const index = productosSeleccionados.value.findIndex(p => p.id === producto.id)
  if (index !== -1) {
    productosSeleccionados.value.splice(index, 1)
  } else if (producto.stock > 0) {
    productosSeleccionados.value.push({ ...producto, cantidad: 1 })
  }
  guardarSession()
}

function estaSeleccionado(id) {
  return productosSeleccionados.value.some(p => p.id === id)
}

function removerProducto(id) {
  productosSeleccionados.value = productosSeleccionados.value.filter(p => p.id !== id)
  guardarSession()
}

function abrirModalCarrito() {
  if (!instanciaCarrito && modalCarrito.value) instanciaCarrito = new window.bootstrap.Modal(modalCarrito.value)
  instanciaCarrito?.show()
}

function cerrarModalCarrito() {
  instanciaCarrito?.hide()
}

function abrirModalEliminar(producto) {
  productoAEliminar.value = producto
  if (!instanciaEliminar && modalEliminar.value) instanciaEliminar = new window.bootstrap.Modal(modalEliminar.value)
  instanciaEliminar?.show()
}

function cerrarModalEliminar() {
  instanciaEliminar?.hide()
  productoAEliminar.value = null
}

async function confirmarEliminar() {
  if (!productoAEliminar.value) return
  try {
    await api.delete(`/api/ProductosApi/${productoAEliminar.value.id}`)
    mostrarExito('✅ Producto eliminado correctamente.')
    await cargarProductos()
    cerrarModalEliminar()
  } catch (err) {
    mostrarError(`❌ Ocurrió un error al intentar eliminar el producto: ${errorMessage(err)}`)
  }
}

function abrirModalEditar(producto) {
  Object.assign(productoEditando, producto)
  if (inputImagen.value) inputImagen.value.value = ''
  if (!instanciaEditar && modalEditar.value) instanciaEditar = new window.bootstrap.Modal(modalEditar.value)
  instanciaEditar?.show()
}

function cerrarModalEditar() {
  instanciaEditar?.hide()
}

async function guardarCambiosProducto() {
  if (!productoEditando.nombre || Number(productoEditando.precio) <= 0) {
    mostrarError('Debe completar los campos correctamente.')
    return
  }

  const datos = new FormData()
  datos.append('Id', productoEditando.id)
  datos.append('Nombre', productoEditando.nombre)
  datos.append('Descripcion', productoEditando.descripcion || '')
  datos.append('Precio', productoEditando.precio)
  datos.append('Stock', productoEditando.stock)
  datos.append('CategoriaId', productoEditando.categoriaId)
  if (inputImagen.value?.files?.length) datos.append('nuevaImagen', inputImagen.value.files[0])

  guardandoProducto.value = true
  try {
    await api.put(`/api/ProductosApi/${productoEditando.id}`, datos)
    mostrarExito('✅ Los cambios del producto fueron guardados.')
    await cargarProductos()
    cerrarModalEditar()
  } catch (err) {
    mostrarError(`❌ No se pudieron guardar los cambios del producto: ${errorMessage(err)}`)
  } finally {
    guardandoProducto.value = false
  }
}

function aumentarCantidad(item) {
  if (item.cantidad < item.stock) {
    item.cantidad++
    actualizarCantidad(item)
  } else {
    mostrarError(`No puedes agregar más de ${item.stock} unidades.`)
  }
}

function disminuirCantidad(item) {
  if (item.cantidad > 1) {
    item.cantidad--
    actualizarCantidad(item)
  } else {
    mostrarError('La cantidad mínima es 1.')
  }
}

function actualizarCantidad(item) {
  if (item.cantidad < 1) {
    item.cantidad = 1
  } else if (item.cantidad > item.stock) {
    mostrarError(`La cantidad no puede superar el stock (${item.stock})`)
    item.cantidad = item.stock
  }
  guardarSession()
}

function irACrearVenta() {
  if (productosSeleccionados.value.length === 0) {
    mostrarError('Debe seleccionar al menos un producto para continuar.')
    return
  }
  guardarSession()
  cerrarModalCarrito()
  router.push('/ventas/nueva')
}

onMounted(() => {
  cargarCategorias()
  cargarSession()
  cargarFiltrosDesdeSession()
  cargarProductos()
})

onUnmounted(() => {
  clearTimeout(timerError)
  clearTimeout(timerExito)
  clearTimeout(debounceTimer)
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
      <!-- Crear Producto -->
      <div class="mb-3 d-flex justify-content-between align-items-center">
        <h2 class="mb-0 d-flex align-items-center">
          <i class="bi bi-box-seam me-2"></i> Administrar Productos
        </h2>
        <RouterLink v-if="esAdmin" to="/productos/nuevo"
          class="btn btn-outline-success d-flex align-items-center gap-2">
          <i class="bi bi-plus-circle"></i> Crear Producto
        </RouterLink>
      </div>

      <!-- Categorias -->
      <div class="mb-4">
        <div class="d-flex flex-wrap gap-3">
          <!-- Todas -->
          <div class="categoria-card d-flex flex-column align-items-center justify-content-center text-center p-2 rounded"
            :class="{
              'border-primary bg-primary text-white': filtros.categoriaId === null,
              'border-secondary': filtros.categoriaId !== null
            }" style="cursor: pointer; flex: 1 1 0; min-width: 80px; height: 100px;"
            @click="cambiarCategoria(null)" title="Todas las categorías">
            <i class="bi bi-card-list fs-2 mb-1"></i>
            <small>Todos</small>
          </div>

          <!-- Otras categorías -->
          <div v-for="cat in categorias" :key="cat.id" class="categoria-card rounded border" :class="{
            'border-primary bg-primary text-white': filtros.categoriaId === cat.id,
            'border-secondary': filtros.categoriaId !== cat.id
          }" style="cursor: pointer; flex: 1 1 0; min-width: 80px; height: 100px; overflow: hidden; position: relative;"
            @click="cambiarCategoria(cat.id)" :title="cat.nombre">
            <template v-if="cat.imagenUrl">
              <img :src="assetUrl(cat.imagenUrl)" alt="Imagen categoría" style="position: absolute; top: 0; left: 0; width: 100%; height: 100%; object-fit: cover; z-index: 0;" />
              <div class="d-flex flex-column align-items-center justify-content-center text-center h-100 w-100 position-relative"
                style="background-color: rgba(0, 0, 0, 0.4); color: white; z-index: 1; padding: 5px;">
                <small class="text-truncate" style="max-width: 90%">{{ cat.nombre }}</small>
              </div>
            </template>
            <template v-else>
              <div class="d-flex flex-column align-items-center justify-content-center text-center h-100 w-100"
                style="padding: 5px;">
                <i class="bi bi-folder fs-2 mb-1"></i>
                <small class="text-truncate" style="max-width: 90%">{{ cat.nombre }}</small>
              </div>
            </template>
          </div>
        </div>
      </div>

      <!-- Buscador -->
      <div class="mb-4">
        <input type="text" v-model="filtros.nombre" @input="cargarProductosDebounce"
          placeholder="🔍 Buscar producto..." class="form-control" />
      </div>

      <!-- Grid de Productos en Cards -->
      <div v-if="cargandoProductos" class="text-center py-5">
        <div class="spinner-border text-primary" role="status"></div>
        <p class="mt-3 text-muted mb-0">Cargando productos...</p>
      </div>
      <div v-else-if="productos.length === 0" class="alert alert-info text-center">
        No se encontraron productos con los filtros seleccionados.
      </div>
      <div v-else class="row">
        <div v-for="producto in productos" :key="producto.id" class="col-md-4 mb-4">
          <div class="card h-100 shadow-sm"
            :class="{ 'border-success': estaSeleccionado(producto.id), 'opacity-75': producto.stock === 0 }">
            <img :src="imagenProducto(producto.imagenUrl)" class="card-img-top bg-white" alt="Imagen producto"
              style="height: 200px; object-fit: contain; padding: 10px;" />
            <div class="card-body d-flex flex-column">
              <h5 class="card-title">{{ producto.nombre }}</h5>
              <p class="card-text">{{ producto.descripcion }}</p>
              <p class="mb-1"><strong>Precio:</strong> {{ formatoPrecio(producto.precio) }}</p>
              <p v-if="estaLogueado"><strong>Stock:</strong> {{ producto.stock }}</p>
              <div class="mb-3 d-flex justify-content-between">
                <button class="btn btn-sm btn-outline-primary" v-if="esAdmin" @click="abrirModalEditar(producto)">
                  <i class="bi bi-pencil"></i> Editar
                </button>
                <button class="btn btn-sm btn-outline-danger" v-if="esAdmin" @click="abrirModalEliminar(producto)">
                  <i class="bi bi-trash"></i> Eliminar
                </button>
              </div>
              <button class="btn mt-auto fw-bold d-block w-100"
                :class="estaSeleccionado(producto.id) ? 'btn-outline-danger' : 'btn-outline-primary'"
                v-if="estaLogueado" @click="toggleSeleccion(producto)" :disabled="producto.stock === 0">
                <i :class="estaSeleccionado(producto.id) ? 'bi bi-x-circle' : 'bi bi-cart-plus'"></i>
                {{ estaSeleccionado(producto.id) ? 'Quitar' : 'Agregar' }}
              </button>
            </div>
          </div>
        </div>
      </div>

      <!-- Paginacion -->
      <nav v-if="totalPaginas > 1" aria-label="Paginación">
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

    <!-- Boton Flotante Para el Carrito -->
    <button class="btn btn-primary rounded-circle shadow-lg d-flex align-items-center justify-content-center"
      style="bottom: 30px; right: 30px; z-index: 1050; width: 60px; height: 60px; position: fixed; transition: all 0.3s ease;"
      v-if="estaLogueado" @click="abrirModalCarrito" :disabled="productosSeleccionados.length === 0" title="Ver carrito">
      <i class="bi bi-cart3 fs-4"></i>
      <span class="position-absolute top-0 start-100 translate-middle badge rounded-pill bg-danger">
        {{ productosSeleccionados.length }}
      </span>
    </button>

    <!-- Modal Carrito -->
    <div class="modal fade" id="modalCarrito" tabindex="-1" aria-labelledby="modalCarritoLabel" aria-hidden="true"
      ref="modalCarrito">
      <div class="modal-dialog modal-xl modal-dialog-scrollable">
        <div class="modal-content border-0 rounded-4 shadow">
          <div class="modal-header border-bottom-0 bg-light rounded-top-4">
            <h5 class="modal-title" id="modalCarritoLabel">Carrito de Productos para Venta</h5>
            <button type="button" class="btn-close" @click="cerrarModalCarrito" aria-label="Cerrar"></button>
          </div>
          <div class="modal-body">
            <div v-if="productosSeleccionados.length > 0">
              <!-- Lista Cards Productos estilo principal -->
              <div class="row">
                <div v-for="item in productosSeleccionados" :key="item.id" class="col-md-4 mb-4">
                  <div class="card h-100 shadow-sm" :class="{ 'border-success': true, 'opacity-75': item.stock === 0 }">
                    <img :src="imagenProducto(item.imagenUrl)" class="card-img-top" alt="Imagen producto"
                      style="height: 180px; object-fit: contain;" />
                    <div class="card-body d-flex flex-column">
                      <h5 class="card-title">{{ item.nombre }}</h5>
                      <p class="card-text">{{ item.descripcion }}</p>
                      <p class="mb-1"><strong>Precio:</strong> {{ formatoPrecio(item.precio) }}</p>
                      <p class="mb-1"><strong>Stock:</strong> {{ item.stock }}</p>

                      <!-- Campo Cantidad con botones + y - -->
                      <div class="mb-2 d-flex align-items-center">
                        <label class="me-2 fw-semibold mb-0">Cantidad:</label>
                        <div class="input-group input-group-sm" style="max-width: 120px;">
                          <button class="btn btn-outline-secondary" type="button" @click="disminuirCantidad(item)">−</button>
                          <input type="number" class="form-control text-center" min="1" :max="item.stock"
                            v-model.number="item.cantidad" @change="actualizarCantidad(item)" />
                          <button class="btn btn-outline-secondary" type="button" @click="aumentarCantidad(item)">+</button>
                        </div>
                      </div>

                      <p><strong>Subtotal:</strong> {{ formatoPrecio(item.precio * item.cantidad) }}</p>
                      <button class="btn btn-sm btn-danger mt-auto" @click="removerProducto(item.id)">
                        <i class="bi bi-trash"></i> Quitar
                      </button>
                    </div>
                  </div>
                </div>
              </div>

              <!-- Total -->
              <div class="mt-4 text-end fs-5 fw-bold">Total: {{ formatoPrecio(totalVenta) }}</div>
            </div>

            <p v-else>No hay productos seleccionados.</p>
          </div>
          <div class="modal-footer justify-content-between">
            <button type="button" class="btn btn-secondary" @click="cerrarModalCarrito">Cerrar</button>
            <a href="#" class="btn btn-success" @click.prevent="irACrearVenta"
              :class="{ disabled: productosSeleccionados.length === 0 }">
              <i class="bi bi-arrow-right-circle"></i> Crear Venta
            </a>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal Eliminar -->
    <div class="modal fade" id="modalEliminarProducto" tabindex="-1" ref="modalEliminar">
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header bg-danger text-white">
            <h5 class="modal-title">Eliminar Producto</h5>
            <button type="button" class="btn-close" @click="cerrarModalEliminar"></button>
          </div>
          <div class="modal-body">
            <p>¿Seguro que querés eliminar <strong>{{ productoAEliminar?.nombre }}</strong>?</p>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" @click="cerrarModalEliminar">Cancelar</button>
            <button class="btn btn-danger" @click="confirmarEliminar">🗑️ Eliminar</button>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal Editar -->
    <div class="modal fade" id="modalEditarProducto" tabindex="-1" ref="modalEditar">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content border-0 rounded-4 shadow">
          <div class="modal-header border-bottom-0 bg-light rounded-top-4">
            <h5 class="modal-title">✏️ Editar Producto</h5>
            <button type="button" class="btn-close" @click="cerrarModalEditar"></button>
          </div>
          <div class="modal-body">
            <form @submit.prevent="guardarCambiosProducto">
              <div class="mb-3">
                <label>Nombre</label>
                <input v-model="productoEditando.nombre" class="form-control" required maxlength="20" />
              </div>
              <div class="mb-3">
                <label>Descripción</label>
                <textarea v-model="productoEditando.descripcion" class="form-control" rows="2" maxlength="500"></textarea>
              </div>
              <div class="mb-3">
                <label>Precio</label>
                <input v-model.number="productoEditando.precio" type="number" min="0" step="0.01" class="form-control"
                  required />
              </div>
              <div class="mb-3">
                <label>Stock</label>
                <input v-model.number="productoEditando.stock" type="number" min="0" class="form-control" required />
              </div>
              <div class="mb-3">
                <label>Categoría</label>
                <select v-model="productoEditando.categoriaId" class="form-select" required>
                  <option disabled value="">Seleccione una categoría</option>
                  <option v-for="cat in categorias" :value="cat.id">{{ cat.nombre }}</option>
                </select>
              </div>
              <div class="mb-3">
                <label>Imagen actual</label>
                <div class="mb-2">
                  <img :src="imagenProducto(productoEditando.imagenUrl)" alt="Imagen producto"
                    style="max-width: 180px; max-height: 180px;" />
                </div>
                <label>Cambiar imagen</label>
                <input ref="inputImagen" type="file" accept="image/*" class="form-control" />
              </div>
              <div class="text-end">
                <button class="btn btn-secondary" type="button" @click="cerrarModalEditar">Cancelar</button>
                <button class="btn btn-primary" type="submit" :disabled="guardandoProducto">
                  {{ guardandoProducto ? 'Guardando...' : '💾 Guardar Cambios' }}
                </button>
              </div>
            </form>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.categoria-card {
  transition: all 0.3s ease;
  user-select: none;
  cursor: pointer;
  border-width: 2px;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  color: inherit;
}

.categoria-card:hover {
  border-color: #0d6efd;
  background-color: #e7f1ff;
  color: #0d6efd;
}

.card {
  transition: transform 0.3s ease, box-shadow 0.3s ease;
  border-radius: 1rem;
  overflow: hidden;
  background-color: #ffffff;
  border: 1px solid #dee2e6;
}

.card:hover {
  transform: translateY(-5px);
  box-shadow: 0 0.5rem 1.2rem rgba(0, 0, 0, 0.15);
}

.card-img-top {
  border-bottom: 1px solid #e0e0e0;
}

.card-body {
  background-color: #f8f9fa;
  border-top: 1px solid #e9ecef;
  border-radius: 0 0 1rem 1rem;
}

.card-title {
  font-size: 1.1rem;
  font-weight: 600;
  color: #003f88;
}

.card-text {
  color: #495057;
  font-size: 0.95rem;
  margin-bottom: 0.5rem;
}

.btn-outline-primary,
.btn-outline-danger {
  transition: all 0.2s ease-in-out;
  font-weight: 500;
}

.btn-outline-primary:hover {
  background-color: #007bff;
  color: #fff;
  border-color: #007bff;
}

.btn-outline-danger:hover {
  background-color: #dc3545;
  color: #fff;
  border-color: #dc3545;
}

.btn[disabled] {
  cursor: not-allowed;
  opacity: 0.5 !important;
}

.border-success {
  border: 2px solid #198754 !important;
}

.opacity-75 {
  opacity: 0.75 !important;
}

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
