<script setup>
import { computed, onMounted, onUnmounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api, errorMessage, assetUrl } from '../api/http'
import { auth } from '../stores/auth'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'
import EmptyState from '../components/EmptyState.vue'
import ProductoImagenModal from '../components/ProductoImagenModal.vue'
import { descargarCodigoBarraProducto } from '../utils/barcode'

const router = useRouter()
const toast = useToasts()

const productoAEliminar = ref(null)
const productoEditando = reactive({ id: null, nombre: '', descripcion: '', precio: 0, stock: 0, categoriaId: '', imagenUrl: '' })
const categorias = ref([])
const productos = ref([])
const filtros = reactive({ categoriaId: null, nombre: '', page: 1, pageSize: 6 })
const totalProductos = ref(0)
const productosSeleccionados = ref([])
const cargandoProductos = ref(false)
const guardandoProducto = ref(false)

const modalCarrito = ref(null)
const modalEliminar = ref(null)
const modalEditar = ref(null)
const inputImagen = ref(null)
const visorImagen = ref(null)
let instanciaCarrito = null
let instanciaEliminar = null
let instanciaEditar = null
let debounceTimer = null

const totalPaginas = computed(() => Math.ceil(totalProductos.value / filtros.pageSize))
const totalVenta = computed(() =>
  productosSeleccionados.value.reduce((acc, item) => acc + Number(item.precio) * Number(item.cantidad), 0)
)
const estaLogueado = computed(() => auth.isAuthenticated.value)
const esAdmin = computed(() => auth.hasRole('Administrador'))
const esStaff = computed(() => auth.isStaff.value)
const esCliente = computed(() => auth.isCliente.value)
const puedeComprar = computed(() => !auth.isAuthenticated.value || auth.isCliente.value || auth.isStaff.value)

function mostrarError(mensaje) { toast.error(mensaje) }
function mostrarExito(mensaje) { toast.success(mensaje) }

function formatoPrecio(valor) {
  return `$${Number(valor || 0).toFixed(2)}`
}

function imagenProducto(url) {
  return assetUrl(url || '/img/sinimagen.jpg')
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
    mostrarExito('Producto eliminado correctamente.')
    await cargarProductos()
    cerrarModalEliminar()
  } catch (err) {
    mostrarError(`No se pudo eliminar el producto: ${errorMessage(err)}`)
  }
}

function descargarCodigoBarra(producto) {
  if (descargarCodigoBarraProducto(producto)) {
    mostrarExito('Código de barras descargado.')
  } else {
    mostrarError('No se pudo generar el código de barras.')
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
    mostrarError('Completá los campos obligatorios correctamente.')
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
    mostrarExito('Los cambios del producto fueron guardados.')
    await cargarProductos()
    cerrarModalEditar()
  } catch (err) {
    mostrarError(`No se pudieron guardar los cambios: ${errorMessage(err)}`)
  } finally {
    guardandoProducto.value = false
  }
}

function aumentarCantidad(item) {
  if (item.cantidad < item.stock) {
    item.cantidad++
    actualizarCantidad(item)
  } else {
    mostrarError(`No podés agregar más de ${item.stock} unidades.`)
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
  if (item.cantidad < 1) item.cantidad = 1
  else if (item.cantidad > item.stock) {
    mostrarError(`La cantidad no puede superar el stock (${item.stock}).`)
    item.cantidad = item.stock
  }
  guardarSession()
}

function irACrearVenta() {
  if (productosSeleccionados.value.length === 0) {
    mostrarError('Seleccioná al menos un producto para continuar.')
    return
  }
  guardarSession()
  cerrarModalCarrito()
  if (!auth.isAuthenticated.value) {
    router.push({ name: 'login', query: { redirect: '/comprar' } })
    return
  }
  router.push(auth.isStaff.value ? '/ventas/nueva' : '/comprar')
}

onMounted(() => {
  cargarCategorias()
  cargarSession()
  cargarFiltrosDesdeSession()
  cargarProductos()
})

onUnmounted(() => clearTimeout(debounceTimer))
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Catálogo" title="Productos" icon="bi bi-box-seam"
      :subtitle="esStaff ? 'Explorá el catálogo, gestioná el stock y armá una venta.' : 'Explorá nuestro catálogo y armá tu pedido online.'">
      <template #actions>
        <RouterLink v-if="esAdmin" to="/productos/nuevo" class="btn btn-primary">
          <i class="bi bi-plus-lg me-1"></i> Nuevo producto
        </RouterLink>
      </template>
    </PageHeader>

    <section class="panel">
      <div class="d-flex flex-wrap gap-2 mb-4" role="group" aria-label="Filtrar por categoría">
        <button type="button" class="filter-chip" :class="{ 'is-active': filtros.categoriaId === null }"
          @click="cambiarCategoria(null)">
          <i class="bi bi-grid"></i> Todos
        </button>
        <button v-for="cat in categorias" :key="cat.id" type="button" class="filter-chip"
          :class="{ 'is-active': filtros.categoriaId === cat.id }" @click="cambiarCategoria(cat.id)">
          <img v-if="cat.imagenUrl" :src="assetUrl(cat.imagenUrl)" alt="" />
          <i v-else class="bi bi-tag"></i>
          {{ cat.nombre }}
        </button>
      </div>

      <div class="search-field mb-4 max-w-420">
        <i class="bi bi-search"></i>
        <input v-model="filtros.nombre" type="search" class="form-control" placeholder="Buscar producto..."
          aria-label="Buscar producto" @input="cargarProductosDebounce" />
      </div>

      <div v-if="cargandoProductos" class="text-center py-5" role="status">
        <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
        <p class="text-muted mt-3 mb-0">Cargando productos...</p>
      </div>

      <EmptyState v-else-if="productos.length === 0" icon="bi-box-seam" title="Sin resultados"
        text="No encontramos productos con los filtros seleccionados.">
        <button type="button" class="btn btn-outline-primary btn-sm" @click="cambiarCategoria(null); filtros.nombre = ''; cargarProductos()">
          Limpiar filtros
        </button>
      </EmptyState>

      <div v-else class="row g-4">
        <div v-for="producto in productos" :key="producto.id" class="col-md-6 col-xl-4">
          <article class="card card-hover h-100" :class="{ 'border-primary': estaSeleccionado(producto.id) }">
            <button type="button" class="product-image-button" :aria-label="`Ampliar imagen y ver descripción de ${producto.nombre}`"
              @click="visorImagen?.abrir(producto)">
              <img :src="imagenProducto(producto.imagenUrl)" class="card-img-top product-image" alt="" />
              <span class="product-image-button__zoom"><i class="bi bi-zoom-in"></i></span>
            </button>
            <div class="card-body d-flex flex-column">
              <div class="d-flex justify-content-between align-items-start gap-2">
                <h3 class="card-title mb-1">{{ producto.nombre }}</h3>
                <span class="badge-soft badge-soft--muted flex-shrink-0">{{ producto.stock > 0 ? `${producto.stock} uds.` : 'Sin stock' }}</span>
              </div>
              <p class="card-text small line-clamp-2 mb-3">{{ producto.descripcion || 'Sin descripción' }}</p>
              <div class="d-flex align-items-baseline justify-content-between mb-3">
                <span class="amount fs-5">{{ formatoPrecio(producto.precio) }}</span>
                <span v-if="estaLogueado" class="text-muted small">Stock: {{ producto.stock }}</span>
              </div>

              <div v-if="esAdmin" class="d-flex flex-column gap-2 mb-3">
                <div class="d-flex gap-2">
                  <button class="btn btn-sm btn-outline-primary flex-fill" type="button" @click="abrirModalEditar(producto)">
                    <i class="bi bi-pencil me-1"></i> Editar
                  </button>
                  <button class="btn btn-sm btn-outline-danger flex-fill" type="button" @click="abrirModalEliminar(producto)">
                    <i class="bi bi-trash me-1"></i> Eliminar
                  </button>
                </div>
                <button class="btn btn-sm btn-outline-secondary" type="button" @click="descargarCodigoBarra(producto)">
                  <i class="bi bi-upc-scan me-1"></i> Descargar código de barras
                </button>
              </div>

              <button type="button" class="btn mt-auto w-100"
                :class="estaSeleccionado(producto.id) ? 'btn-outline-danger' : 'btn-primary'"
                :disabled="producto.stock === 0" @click="toggleSeleccion(producto)">
                <i class="bi me-1" :class="estaSeleccionado(producto.id) ? 'bi-x-circle' : 'bi-cart-plus'"></i>
                {{ estaSeleccionado(producto.id) ? 'Quitar del carrito' : (producto.stock === 0 ? 'Sin stock' : 'Agregar al carrito') }}
              </button>
            </div>
          </article>
        </div>
      </div>

      <nav v-if="totalPaginas > 1" aria-label="Paginación de productos" class="mt-4 d-flex justify-content-center">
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

    <button v-if="estaLogueado || productosSeleccionados.length > 0" type="button" class="cart-fab" :disabled="productosSeleccionados.length === 0"
      :title="`Ver carrito (${productosSeleccionados.length})`" aria-label="Ver carrito" @click="abrirModalCarrito">
      <i class="bi bi-cart3"></i>
      <span v-if="productosSeleccionados.length" class="cart-fab__count">{{ productosSeleccionados.length }}</span>
    </button>

    <!-- Carrito -->
    <div ref="modalCarrito" class="modal fade" tabindex="-1" aria-labelledby="modalCarritoLabel" aria-hidden="true">
      <div class="modal-dialog modal-xl modal-dialog-scrollable">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalCarritoLabel" class="modal-title"><i class="bi bi-cart3 me-2"></i>{{ esStaff ? 'Carrito de venta' : 'Mi carrito' }}</h5>
            <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModalCarrito"></button>
          </div>
          <div class="modal-body">
            <div v-if="productosSeleccionados.length" class="row g-3">
              <div v-for="item in productosSeleccionados" :key="item.id" class="col-md-6 col-xl-4">
                <article class="card h-100">
                  <img :src="imagenProducto(item.imagenUrl)" class="card-img-top product-image" alt="" />
                  <div class="card-body d-flex flex-column">
                    <h3 class="card-title h6">{{ item.nombre }}</h3>
                    <p class="card-text small mb-1">Precio: {{ formatoPrecio(item.precio) }}</p>
                    <p class="text-muted small mb-2">Stock: {{ item.stock }}</p>
                    <div class="d-flex align-items-center gap-2 mb-3">
                      <span class="small fw-semibold">Cantidad</span>
                      <div class="input-group input-group-sm no-spinners max-w-130">
                        <button class="btn btn-outline-secondary" type="button" aria-label="Disminuir cantidad"
                          @click="disminuirCantidad(item)">−</button>
                        <input v-model.number="item.cantidad" type="number" class="form-control text-center" min="1"
                          :max="item.stock" @change="actualizarCantidad(item)" />
                        <button class="btn btn-outline-secondary" type="button" aria-label="Aumentar cantidad"
                          @click="aumentarCantidad(item)">+</button>
                      </div>
                    </div>
                    <div class="d-flex justify-content-between align-items-center mt-auto">
                      <span class="amount">{{ formatoPrecio(item.precio * item.cantidad) }}</span>
                      <button type="button" class="btn btn-sm btn-outline-danger" @click="removerProducto(item.id)">
                        <i class="bi bi-trash"></i>
                      </button>
                    </div>
                  </div>
                </article>
              </div>
            </div>
            <EmptyState v-else icon="bi-cart" title="El carrito está vacío" text="Agregá productos desde el catálogo." />
          </div>
          <div class="modal-footer justify-content-between">
            <button type="button" class="btn btn-outline-secondary" @click="cerrarModalCarrito">Cerrar</button>
            <div class="d-flex align-items-center gap-3">
              <span class="amount">Total: {{ formatoPrecio(totalVenta) }}</span>
              <button type="button" class="btn btn-success" :disabled="!productosSeleccionados.length" @click="irACrearVenta">
                {{ esStaff ? 'Continuar venta' : (estaLogueado ? 'Finalizar compra' : 'Iniciar sesión para comprar') }} <i class="bi bi-arrow-right ms-1"></i>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- Eliminar -->
    <div ref="modalEliminar" class="modal fade" tabindex="-1" aria-labelledby="modalEliminarLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalEliminarLabel" class="modal-title text-danger"><i class="bi bi-exclamation-triangle me-2"></i>Eliminar producto</h5>
            <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModalEliminar"></button>
          </div>
          <div class="modal-body">
            <p class="mb-0">¿Estás seguro de eliminar <strong>{{ productoAEliminar?.nombre }}</strong>? Esta acción no se puede deshacer.</p>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" @click="cerrarModalEliminar">Cancelar</button>
            <button type="button" class="btn btn-danger" @click="confirmarEliminar">Eliminar</button>
          </div>
        </div>
      </div>
    </div>

    <!-- Editar -->
    <div ref="modalEditar" class="modal fade" tabindex="-1" aria-labelledby="modalEditarLabel" aria-hidden="true">
      <div class="modal-dialog modal-lg modal-dialog-centered modal-dialog-scrollable">
        <div class="modal-content">
          <form @submit.prevent="guardarCambiosProducto">
            <div class="modal-header">
              <h5 id="modalEditarLabel" class="modal-title"><i class="bi bi-pencil me-2"></i>Editar producto</h5>
              <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModalEditar"></button>
            </div>
            <div class="modal-body">
              <div class="row g-3">
                <div class="col-md-8">
                  <label class="form-label" for="editNombre">Nombre</label>
                  <input id="editNombre" v-model="productoEditando.nombre" class="form-control" required maxlength="20" />
                </div>
                <div class="col-md-4">
                  <label class="form-label" for="editCategoria">Categoría</label>
                  <select id="editCategoria" v-model="productoEditando.categoriaId" class="form-select" required>
                    <option disabled value="">Seleccioná una categoría</option>
                    <option v-for="cat in categorias" :key="cat.id" :value="cat.id">{{ cat.nombre }}</option>
                  </select>
                </div>
                <div class="col-12">
                  <label class="form-label" for="editDescripcion">Descripción</label>
                  <textarea id="editDescripcion" v-model="productoEditando.descripcion" class="form-control" rows="2"
                    maxlength="500"></textarea>
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="editPrecio">Precio</label>
                  <input id="editPrecio" v-model.number="productoEditando.precio" type="number" class="form-control no-spinners"
                    min="0" step="0.01" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="editStock">Stock</label>
                  <input id="editStock" v-model.number="productoEditando.stock" type="number"
                    class="form-control no-spinners" min="0" required />
                </div>
                <div class="col-12">
                  <label class="form-label" for="editImagen">Imagen</label>
                  <div class="image-preview mb-2">
                    <img :src="imagenProducto(productoEditando.imagenUrl)" alt="Imagen actual del producto" />
                  </div>
                  <input id="editImagen" ref="inputImagen" type="file" accept="image/*" class="form-control" />
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-outline-secondary" @click="cerrarModalEditar">Cancelar</button>
              <button type="submit" class="btn btn-primary" :disabled="guardandoProducto">
                <span v-if="guardandoProducto" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
                Guardar cambios
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <ProductoImagenModal ref="visorImagen" />
  </div>
</template>
