<script setup>
import { onMounted, onUnmounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api, errorMessage, assetUrl } from '../api/http'

const router = useRouter()

const producto = reactive({
  CategoriaId: '',
  Nombre: '',
  Descripcion: '',
  Precio: '',
  Stock: ''
})

const categorias = ref([])
const cargandoCategorias = ref(false)
const guardando = ref(false)
const imagen = ref(null)
const preview = ref(null)
const errores = ref({})
const errorGeneral = ref('')

function validar() {
  const nuevosErrores = {}

  if (!producto.CategoriaId) nuevosErrores.CategoriaId = 'Seleccione una categoría.'
  if (!producto.Nombre || !producto.Nombre.trim()) {
    nuevosErrores.Nombre = 'El nombre del producto es obligatorio.'
  } else if (producto.Nombre.trim().length > 20) {
    nuevosErrores.Nombre = 'El nombre no puede superar los 20 caracteres.'
  }
  if ((producto.Descripcion || '').length > 500) {
    nuevosErrores.Descripcion = 'La descripción no puede superar los 500 caracteres.'
  }
  if (producto.Precio === '' || Number(producto.Precio) <= 0 || Number.isNaN(Number(producto.Precio))) {
    nuevosErrores.Precio = 'El precio debe ser mayor que cero.'
  }
  if (producto.Stock === '' || !Number.isInteger(Number(producto.Stock)) || Number(producto.Stock) < 0) {
    nuevosErrores.Stock = 'El stock debe ser un número positivo.'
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
    errorGeneral.value = errorMessage(err)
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
  errorGeneral.value = ''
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
    await api.post('/api/ProductosApi', datos)
    await router.push('/productos')
  } catch (err) {
    errorGeneral.value = errorMessage(err)
  } finally {
    guardando.value = false
  }
}

onMounted(cargarCategorias)

onUnmounted(() => {
  if (preview.value) URL.revokeObjectURL(preview.value)
})
</script>

<template>
  <div class="container-fluid py-5">
    <div class="row justify-content-center">
      <div class="col-md-8">
        <div class="card shadow rounded-4 border-0">
          <div class="card-header bg-primary text-white d-flex justify-content-between align-items-center rounded-top-4">
            <h4 class="mb-0"><i class="bi bi-box-seam me-2"></i> Crear Producto</h4>
          </div>
          <div class="card-body p-4">
            <form enctype="multipart/form-data" novalidate @submit.prevent="guardar">
              <div v-if="errorGeneral" class="alert alert-danger mb-3">{{ errorGeneral }}</div>

              <!-- Categoría -->
              <div class="mb-3">
                <label for="categoriaId" class="form-label fw-semibold">Categoría</label>
                <div class="input-group">
                  <select id="categoriaId" v-model="producto.CategoriaId" class="form-select"
                    :class="{ 'is-invalid': errores.CategoriaId }">
                    <option value="">-- Seleccione una categoría --</option>
                    <option v-for="cat in categorias" :key="cat.id" :value="cat.id">{{ cat.nombre }}</option>
                  </select>
                  <RouterLink to="/categorias" class="btn btn-outline-info">
                    <i class="bi bi-tags"></i> Ver Categorías
                  </RouterLink>
                  <div v-if="errores.CategoriaId" class="invalid-feedback">{{ errores.CategoriaId }}</div>
                </div>
                <small v-if="cargandoCategorias" class="text-muted">Cargando categorías...</small>
              </div>

              <!-- Nombre -->
              <div class="mb-3">
                <label for="nombre" class="form-label fw-semibold">Nombre</label>
                <input id="nombre" v-model="producto.Nombre" class="form-control"
                  :class="{ 'is-invalid': errores.Nombre }" maxlength="20" placeholder="Ej: Caña telescópica" />
                <div v-if="errores.Nombre" class="invalid-feedback">{{ errores.Nombre }}</div>
              </div>

              <!-- Descripción -->
              <div class="mb-3">
                <label for="descripcion" class="form-label fw-semibold">Descripción</label>
                <textarea id="descripcion" v-model="producto.Descripcion" class="form-control"
                  :class="{ 'is-invalid': errores.Descripcion }" rows="3" maxlength="500"
                  placeholder="Breve descripción del producto"></textarea>
                <div v-if="errores.Descripcion" class="invalid-feedback">{{ errores.Descripcion }}</div>
              </div>

              <!-- Precio -->
              <div class="mb-3">
                <label for="precio" class="form-label fw-semibold">Precio</label>
                <input id="precio" v-model="producto.Precio" class="form-control"
                  :class="{ 'is-invalid': errores.Precio }" type="number" step="0.01" min="0.01"
                  placeholder="Ej: 1999.99" />
                <div v-if="errores.Precio" class="invalid-feedback">{{ errores.Precio }}</div>
              </div>

              <!-- Stock -->
              <div class="mb-3">
                <label for="stock" class="form-label fw-semibold">Stock</label>
                <input id="stock" v-model="producto.Stock" class="form-control"
                  :class="{ 'is-invalid': errores.Stock }" type="number" min="0" step="1"
                  placeholder="Cantidad disponible" />
                <div v-if="errores.Stock" class="invalid-feedback">{{ errores.Stock }}</div>
              </div>

              <!-- Imagen -->
              <div class="mb-3">
                <label for="imagen" class="form-label fw-semibold">Imagen</label>
                <input id="imagen" type="file" name="imagen" accept="image/*" class="form-control"
                  @change="previewImage" />
                <div v-if="preview" class="mt-3 text-center">
                  <img :src="preview" alt="Vista previa" class="img-thumbnail rounded shadow"
                    style="max-height: 200px;" />
                </div>
              </div>

              <!-- Botones -->
              <div class="d-flex justify-content-end gap-2 mt-4">
                <RouterLink to="/productos" class="btn btn-outline-secondary">
                  <i class="bi bi-x-circle"></i> Cancelar
                </RouterLink>
                <button type="submit" class="btn btn-success" :disabled="guardando">
                  <i class="bi bi-save2"></i> {{ guardando ? 'Guardando...' : 'Guardar' }}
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
.card {
  border-radius: 1.5rem;
  box-shadow: 0 8px 20px rgba(0, 0, 0, 0.08);
}

.card-header {
  background: linear-gradient(90deg, #003f88, #007bff);
  color: white;
  border-top-left-radius: 1.5rem;
  border-top-right-radius: 1.5rem;
}

.form-label {
  color: #003f88;
}

.form-control:focus,
.form-select:focus {
  border-color: #007bff;
  box-shadow: 0 0 0 0.2rem rgba(0, 123, 255, 0.25);
}

.btn-outline-info {
  border-color: #007bff;
  color: #007bff;
}

.btn-outline-info:hover {
  background-color: #007bff;
  color: white;
}

.btn-success {
  background-color: #00c851;
  border-color: #00c851;
}

.btn-success:hover {
  background-color: #007e33;
  border-color: #007e33;
}

.btn-outline-secondary:hover {
  background-color: #dee2e6;
}

.img-thumbnail {
  border: 2px solid #007bff;
  padding: 4px;
}

.bi {
  vertical-align: middle;
}

@media (max-width: 576px) {
  .card {
    margin: 1rem;
  }

  .img-thumbnail {
    max-width: 100%;
  }
}
</style>
