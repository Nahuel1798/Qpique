<script setup>
import { nextTick, onMounted, onUnmounted, reactive, ref } from 'vue'
import { api, errorMessage } from '../api/http'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'
import { codigoBarraProducto, dibujarCodigoBarra, descargarCodigoBarraProducto } from '../utils/barcode'

const toast = useToasts()

const producto = reactive({ CategoriaId: '', Nombre: '', Descripcion: '', Precio: '', Stock: '' })
const categorias = ref([])
const cargandoCategorias = ref(false)
const guardando = ref(false)
const imagen = ref(null)
const preview = ref(null)
const inputImagen = ref(null)
const errores = ref({})
const productoCreado = ref(null)
const codigoCreado = ref('')
const canvasCodigoBarra = ref(null)

function validar() {
  const nuevosErrores = {}
  if (!producto.CategoriaId) nuevosErrores.CategoriaId = 'Seleccioná una categoría.'
  if (!producto.Nombre?.trim()) nuevosErrores.Nombre = 'El nombre del producto es obligatorio.'
  else if (producto.Nombre.trim().length > 20) nuevosErrores.Nombre = 'El nombre no puede superar los 20 caracteres.'
  if ((producto.Descripcion || '').length > 500) nuevosErrores.Descripcion = 'La descripción no puede superar los 500 caracteres.'
  if (producto.Precio === '' || Number(producto.Precio) <= 0 || Number.isNaN(Number(producto.Precio))) {
    nuevosErrores.Precio = 'El precio debe ser mayor que cero.'
  }
  if (producto.Stock === '' || !Number.isInteger(Number(producto.Stock)) || Number(producto.Stock) < 0) {
    nuevosErrores.Stock = 'El stock debe ser un número entero positivo.'
  }
  errores.value = nuevosErrores
  return Object.keys(nuevosErrores).length === 0
}

async function cargarCategorias() {
  cargandoCategorias.value = true
  try {
    const { data } = await api.get('/api/ProductosApi/Categorias')
    categorias.value = data || []
  } catch (err) {
    toast.error(errorMessage(err))
  } finally {
    cargandoCategorias.value = false
  }
}

function previewImage(event) {
  const file = event.target.files?.[0]
  if (preview.value) URL.revokeObjectURL(preview.value)
  imagen.value = file || null
  preview.value = file ? URL.createObjectURL(file) : null
}

async function guardar() {
  errores.value = {}
  if (!validar()) return

  const datos = new FormData()
  datos.append('Nombre', producto.Nombre.trim())
  datos.append('Descripcion', producto.Descripcion || '')
  datos.append('Precio', producto.Precio)
  datos.append('Stock', producto.Stock)
  datos.append('CategoriaId', producto.CategoriaId)
  if (imagen.value) datos.append('imagen', imagen.value)

  guardando.value = true
  try {
    const { data } = await api.post('/api/ProductosApi', datos)
    productoCreado.value = data
    codigoCreado.value = codigoBarraProducto(data.id)
    toast.success('Producto creado correctamente.')
    await nextTick()
    dibujarCodigoBarra(canvasCodigoBarra.value, codigoCreado.value)
  } catch (err) {
    toast.error(errorMessage(err))
  } finally {
    guardando.value = false
  }
}

function descargarCodigo() {
  if (descargarCodigoBarraProducto(productoCreado.value)) {
    toast.success('Código de barras descargado.')
  } else {
    toast.error('No se pudo generar el código de barras.')
  }
}

function crearOtroProducto() {
  productoCreado.value = null
  codigoCreado.value = ''
  Object.assign(producto, { CategoriaId: '', Nombre: '', Descripcion: '', Precio: '', Stock: '' })
  imagen.value = null
  if (preview.value) URL.revokeObjectURL(preview.value)
  preview.value = null
  if (inputImagen.value) inputImagen.value.value = ''
  errores.value = {}
}

onMounted(cargarCategorias)
onUnmounted(() => {
  if (preview.value) URL.revokeObjectURL(preview.value)
})
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Catálogo" title="Nuevo producto" icon="bi bi-box-seam"
      subtitle="Completá los datos y agregá una imagen para el catálogo.">
      <template #actions>
        <RouterLink to="/productos" class="btn btn-outline-secondary">
          <i class="bi bi-arrow-left me-1"></i> Volver
        </RouterLink>
      </template>
    </PageHeader>

    <section v-if="productoCreado" class="panel text-center">
      <div class="barcode-result-icon mx-auto mb-3">
        <i class="bi bi-check2-circle"></i>
      </div>
      <h2 class="h4 mb-1">Producto creado correctamente</h2>
      <p class="text-muted mb-4">{{ productoCreado.nombre }}</p>

      <div class="barcode-result mb-3">
        <canvas ref="canvasCodigoBarra" class="img-fluid" aria-label="Código de barras del producto"></canvas>
      </div>
      <p class="text-muted small mb-4">
        Código Code 128: <strong class="font-monospace">{{ codigoCreado }}</strong>
      </p>

      <div class="d-flex flex-wrap justify-content-center gap-2">
        <button type="button" class="btn btn-primary" @click="descargarCodigo">
          <i class="bi bi-download me-1"></i> Descargar código de barras
        </button>
        <button type="button" class="btn btn-outline-primary" @click="crearOtroProducto">
          <i class="bi bi-plus-lg me-1"></i> Crear otro producto
        </button>
        <RouterLink to="/productos" class="btn btn-outline-secondary">
          <i class="bi bi-box-seam me-1"></i> Ir al catálogo
        </RouterLink>
      </div>
    </section>

    <section v-else class="panel">
      <form enctype="multipart/form-data" novalidate @submit.prevent="guardar">
        <p class="form-section-title">Información del producto</p>
        <div class="row g-3">
          <div class="col-md-7">
            <label class="form-label" for="categoriaId">Categoría</label>
            <div class="input-group">
              <select id="categoriaId" v-model="producto.CategoriaId" class="form-select"
                :class="{ 'is-invalid': errores.CategoriaId }">
                <option value="">Seleccioná una categoría</option>
                <option v-for="cat in categorias" :key="cat.id" :value="cat.id">{{ cat.nombre }}</option>
              </select>
              <RouterLink to="/categorias" class="btn btn-outline-primary" title="Gestionar categorías">
                <i class="bi bi-tags"></i>
              </RouterLink>
            </div>
            <div v-if="errores.CategoriaId" class="invalid-feedback d-block">{{ errores.CategoriaId }}</div>
            <div v-if="cargandoCategorias" class="form-text">Cargando categorías...</div>
          </div>
          <div class="col-md-5">
            <label class="form-label" for="nombre">Nombre</label>
            <input id="nombre" v-model="producto.Nombre" class="form-control" :class="{ 'is-invalid': errores.Nombre }"
              maxlength="20" placeholder="Ej: Caña telescópica" />
            <div v-if="errores.Nombre" class="invalid-feedback d-block">{{ errores.Nombre }}</div>
          </div>
          <div class="col-12">
            <label class="form-label" for="descripcion">Descripción</label>
            <textarea id="descripcion" v-model="producto.Descripcion" class="form-control"
              :class="{ 'is-invalid': errores.Descripcion }" rows="3" maxlength="500"
              placeholder="Breve descripción del producto"></textarea>
            <div v-if="errores.Descripcion" class="invalid-feedback d-block">{{ errores.Descripcion }}</div>
          </div>
          <div class="col-md-6">
            <label class="form-label" for="precio">Precio</label>
            <div class="input-group">
              <span class="input-group-text">$</span>
              <input id="precio" v-model="producto.Precio" class="form-control no-spinners"
                :class="{ 'is-invalid': errores.Precio }" type="number" step="0.01" min="0.01" placeholder="0.00" />
            </div>
            <div v-if="errores.Precio" class="invalid-feedback d-block">{{ errores.Precio }}</div>
          </div>
          <div class="col-md-6">
            <label class="form-label" for="stock">Stock inicial</label>
            <input id="stock" v-model="producto.Stock" class="form-control no-spinners"
              :class="{ 'is-invalid': errores.Stock }" type="number" min="0" step="1" placeholder="0" />
            <div v-if="errores.Stock" class="invalid-feedback d-block">{{ errores.Stock }}</div>
          </div>
        </div>

        <p class="form-section-title mt-4">Imagen</p>
        <div class="row g-3 align-items-center">
          <div class="col-md-5">
            <input id="imagen" ref="inputImagen" type="file" accept="image/*" class="form-control" @change="previewImage" />
            <div class="form-text">Formatos de imagen admitidos. Tamaño máximo según configuración del servidor.</div>
          </div>
          <div class="col-md-7">
            <div class="image-preview">
              <img v-if="preview" :src="preview" alt="Vista previa de la imagen" />
              <span v-else class="text-muted small"><i class="bi bi-image me-2"></i>Vista previa</span>
            </div>
          </div>
        </div>

        <div class="divider"></div>
        <div class="d-flex flex-wrap justify-content-end gap-2">
          <RouterLink to="/productos" class="btn btn-outline-secondary">Cancelar</RouterLink>
          <button type="submit" class="btn btn-primary" :disabled="guardando">
            <span v-if="guardando" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
            <i v-else class="bi bi-check-lg me-1"></i>
            Guardar producto
          </button>
        </div>
      </form>
    </section>
  </div>
</template>
