<script setup>
import { onBeforeUnmount, onMounted, reactive, ref } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'

const categorias = ref([])
const cargando = ref(true)

const esEdicion = ref(false)
const form = reactive({ id: 0, nombre: '' })
const imagenArchivo = ref(null)
const previewImagen = ref(null)

const modalCategoriaRef = ref(null)
const modalEliminarRef = ref(null)
let modalCategoria, modalEliminar

const categoriaEliminar = reactive({ id: 0, nombre: '' })

const errorMensaje = ref('')
const exitoMensaje = ref('')
let errorTimer, exitoTimer

function mostrarError(mensaje) {
  clearTimeout(errorTimer)
  errorMensaje.value = mensaje
  errorTimer = setTimeout(() => (errorMensaje.value = ''), 5000)
}

function mostrarExito(mensaje) {
  clearTimeout(exitoTimer)
  exitoMensaje.value = mensaje
  exitoTimer = setTimeout(() => (exitoMensaje.value = ''), 4000)
}

function limpiarPreview() {
  if (previewImagen.value && previewImagen.value.startsWith('blob:')) {
    URL.revokeObjectURL(previewImagen.value)
  }
  previewImagen.value = null
}

async function cargarCategorias() {
  cargando.value = true
  try {
    const { data } = await api.get('/api/CategoriasApi')
    categorias.value = Array.isArray(data) ? data : []
  } catch (err) {
    mostrarError('Error al cargar categorías: ' + errorMessage(err))
  } finally {
    cargando.value = false
  }
}

function abrirModalCrear() {
  esEdicion.value = false
  form.id = 0
  form.nombre = ''
  imagenArchivo.value = null
  limpiarPreview()
  modalCategoria?.show()
}

function abrirModalEditar(categoria) {
  esEdicion.value = true
  form.id = categoria.id
  form.nombre = categoria.nombre
  imagenArchivo.value = null
  limpiarPreview()
  previewImagen.value = categoria.imagenUrl ? assetUrl(categoria.imagenUrl) : null
  modalCategoria?.show()
}

function cerrarModal() {
  modalCategoria?.hide()

  form.id = 0
  form.nombre = ''
  imagenArchivo.value = null
  limpiarPreview()

  const inputFile = modalCategoriaRef.value?.querySelector('#imagen')
  if (inputFile) inputFile.value = ''
}

function cambiarImagen(event) {
  limpiarPreview()
  const file = event.target.files?.[0] || null
  if (file) {
    imagenArchivo.value = file
    previewImagen.value = URL.createObjectURL(file)
  } else {
    imagenArchivo.value = null
  }
}

async function guardarCategoria() {
  try {
    const data = new FormData()
    data.append('Id', form.id.toString())
    data.append('Nombre', form.nombre)
    if (imagenArchivo.value) {
      data.append(esEdicion.value ? 'Imagen' : 'imagen', imagenArchivo.value)
    }

    if (esEdicion.value) {
      await api.put(`/api/CategoriasApi/${form.id}`, data)
      mostrarExito('✅ Categoría actualizada correctamente.')
    } else {
      await api.post('/api/CategoriasApi', data)
      mostrarExito('✅ Categoría creada exitosamente.')
    }

    await cargarCategorias()
    cerrarModal()
  } catch (err) {
    mostrarError('❌ Error al guardar categoría: ' + errorMessage(err))
  }
}

function abrirModalEliminar(categoria) {
  categoriaEliminar.id = categoria.id
  categoriaEliminar.nombre = categoria.nombre
  modalEliminar?.show()
}

function cerrarModalEliminar() {
  modalEliminar?.hide()
  categoriaEliminar.id = 0
  categoriaEliminar.nombre = ''
}

async function confirmarEliminarCategoria() {
  try {
    await api.delete(`/api/CategoriasApi/${categoriaEliminar.id}`)
    await cargarCategorias()
    cerrarModalEliminar()
    mostrarExito('🗑️ Categoría eliminada exitosamente.')
  } catch (err) {
    mostrarError(errorMessage(err) || '❌ Error al eliminar categoría.')
  }
}

onMounted(() => {
  if (window.bootstrap) {
    modalCategoria = new window.bootstrap.Modal(modalCategoriaRef.value)
    modalEliminar = new window.bootstrap.Modal(modalEliminarRef.value)
  }
  cargarCategorias()
})

onBeforeUnmount(() => {
  clearTimeout(errorTimer)
  clearTimeout(exitoTimer)
  limpiarPreview()
  modalCategoria?.dispose()
  modalEliminar?.dispose()
})
</script>

<template>
  <div class="container-fluid py-4">
    <!-- Notificaciones -->
    <div class="toast-container position-fixed top-0 end-0 p-3" style="z-index: 1080;">
      <div class="toast align-items-center text-bg-danger border-0 show" role="alert" v-if="errorMensaje">
        <div class="d-flex">
          <div class="toast-body">{{ errorMensaje }}</div>
          <button type="button" class="btn-close btn-close-white me-2 m-auto" aria-label="Cerrar"
            @click="errorMensaje = ''"></button>
        </div>
      </div>
      <div class="toast align-items-center text-bg-success border-0 show" role="alert" v-if="exitoMensaje">
        <div class="d-flex">
          <div class="toast-body">{{ exitoMensaje }}</div>
          <button type="button" class="btn-close btn-close-white me-2 m-auto" aria-label="Cerrar"
            @click="exitoMensaje = ''"></button>
        </div>
      </div>
    </div>

    <div class="contenido-glass">
      <!-- Encabezado -->
      <div class="mb-3 d-flex justify-content-between align-items-center">
        <h2 class="mb-0 d-flex align-items-center">
          <i class="bi bi-box-seam me-2"></i> Categorías
        </h2>
        <button class="btn btn-outline-success d-flex align-items-center gap-2" @click="abrirModalCrear">
          <i class="bi bi-plus-circle"></i> Nueva Categoría
        </button>
      </div>

      <div v-if="cargando" class="text-center my-5">
        <div class="spinner-border text-primary" role="status">
          <span class="visually-hidden">Cargando...</span>
        </div>
      </div>

      <!-- Lista de Categorias -->
      <div v-else class="row">
        <div v-if="!categorias.length" class="col-12">
          <div class="alert alert-info text-center">No hay categorías cargadas.</div>
        </div>
        <div v-for="categoria in categorias" :key="categoria.id" class="col-md-4 mb-4">
          <div class="card shadow-sm h-100 border-0 rounded-4">
            <img v-if="categoria.imagenUrl" :src="assetUrl(categoria.imagenUrl)" class="card-img-top rounded-top-4"
              alt="Imagen categoría" style="height:180px; object-fit:cover;" />
            <div class="card-body d-flex flex-column">
              <h5 class="card-title text-truncate">{{ categoria.nombre }}</h5>
              <span class="badge bg-secondary align-self-start mb-3">
                {{ categoria.estado ? 'Inactiva' : 'Activa' }}
              </span>
              <div class="mt-auto d-flex justify-content-between">
                <button class="btn btn-outline-primary btn-sm" @click="abrirModalEditar(categoria)">
                  <i class="bi bi-pencil"></i> Editar
                </button>
                <button class="btn btn-outline-danger btn-sm" @click="abrirModalEliminar(categoria)">
                  <i class="bi bi-trash"></i> Eliminar
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal Crear/Editar -->
    <div class="modal fade" id="modalCategoria" tabindex="-1" aria-hidden="true" ref="modalCategoriaRef">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content border-0 rounded-4 shadow">
          <form @submit.prevent="guardarCategoria" enctype="multipart/form-data">
            <div class="modal-header border-bottom-0 bg-light rounded-top-4">
              <h5 class="modal-title fw-semibold">
                {{ esEdicion ? '✏️ Editar Categoría' : '➕ Nueva Categoría' }}
              </h5>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"
                @click="cerrarModal"></button>
            </div>
            <div class="modal-body">
              <div class="mb-3">
                <label for="nombre" class="form-label">Nombre</label>
                <input type="text" id="nombre" v-model="form.nombre" class="form-control" required maxlength="30" />
              </div>
              <div class="mb-3">
                <label for="imagen" class="form-label">Imagen</label>
                <input type="file" id="imagen" @change="cambiarImagen" accept="image/*" class="form-control" />
              </div>
              <div v-if="previewImagen" class="mb-3 text-center">
                <label class="form-label d-block">Previsualización</label>
                <img :src="previewImagen" alt="Previsualización" class="img-fluid rounded shadow-sm border"
                  style="max-height: 200px;" />
              </div>
            </div>
            <div class="modal-footer border-top-0">
              <button type="button" class="btn btn-secondary" data-bs-dismiss="modal"
                @click="cerrarModal">Cancelar</button>
              <button type="submit" class="btn btn-primary">
                {{ esEdicion ? '💾 Guardar cambios' : '✅ Crear' }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Modal Confirmar Eliminación -->
    <div class="modal fade" id="modalEliminar" tabindex="-1" aria-hidden="true" ref="modalEliminarRef">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content border-0 rounded-4 shadow">
          <div class="modal-header bg-danger text-white rounded-top-4">
            <h5 class="modal-title">Confirmar Eliminación</h5>
            <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal" aria-label="Cerrar"
              @click="cerrarModalEliminar"></button>
          </div>
          <div class="modal-body">
            <p>¿Seguro que desea eliminar la categoría <strong>{{ categoriaEliminar.nombre }}</strong>?</p>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal"
              @click="cerrarModalEliminar">Cancelar</button>
            <button type="button" class="btn btn-danger" @click="confirmarEliminarCategoria">Eliminar</button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
