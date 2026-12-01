<script setup>
import { onBeforeUnmount, onMounted, reactive, ref } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'
import EmptyState from '../components/EmptyState.vue'

const toast = useToasts()

const categorias = ref([])
const cargando = ref(true)
const esEdicion = ref(false)
const form = reactive({ id: 0, nombre: '' })
const imagenArchivo = ref(null)
const previewImagen = ref(null)
const modalCategoriaRef = ref(null)
const modalEliminarRef = ref(null)
const categoriaEliminar = reactive({ id: 0, nombre: '' })
let modalCategoria, modalEliminar

function limpiarPreview() {
  if (previewImagen.value?.startsWith('blob:')) URL.revokeObjectURL(previewImagen.value)
  previewImagen.value = null
}

async function cargarCategorias() {
  cargando.value = true
  try {
    const { data } = await api.get('/api/CategoriasApi')
    categorias.value = Array.isArray(data) ? data : []
  } catch (err) {
    toast.error('Error al cargar categorías: ' + errorMessage(err))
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
  imagenArchivo.value = file
  if (file) previewImagen.value = URL.createObjectURL(file)
}

async function guardarCategoria() {
  if (!form.nombre.trim()) {
    toast.error('El nombre de la categoría es obligatorio.')
    return
  }
  try {
    const data = new FormData()
    data.append('Id', form.id.toString())
    data.append('Nombre', form.nombre.trim())
    if (imagenArchivo.value) data.append(esEdicion.value ? 'Imagen' : 'imagen', imagenArchivo.value)

    if (esEdicion.value) {
      await api.put(`/api/CategoriasApi/${form.id}`, data)
      toast.success('Categoría actualizada correctamente.')
    } else {
      await api.post('/api/CategoriasApi', data)
      toast.success('Categoría creada correctamente.')
    }
    await cargarCategorias()
    cerrarModal()
  } catch (err) {
    toast.error('Error al guardar la categoría: ' + errorMessage(err))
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
    toast.success('Categoría eliminada correctamente.')
  } catch (err) {
    toast.error(errorMessage(err) || 'Error al eliminar la categoría.')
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
  limpiarPreview()
  modalCategoria?.dispose()
  modalEliminar?.dispose()
})
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Catálogo" title="Categorías" icon="bi bi-tags"
      subtitle="Organizá los productos del catálogo por categoría.">
      <template #actions>
        <button type="button" class="btn btn-primary" @click="abrirModalCrear">
          <i class="bi bi-plus-lg me-1"></i> Nueva categoría
        </button>
      </template>
    </PageHeader>

    <section class="panel">
      <div v-if="cargando" class="text-center py-5" role="status">
        <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
      </div>

      <EmptyState v-else-if="!categorias.length" icon="bi-tags" title="No hay categorías"
        text="Creá la primera categoría para organizar tu catálogo.">
        <button type="button" class="btn btn-primary btn-sm" @click="abrirModalCrear">Nueva categoría</button>
      </EmptyState>

      <div v-else class="row g-4">
        <div v-for="categoria in categorias" :key="categoria.id" class="col-md-6 col-xl-4">
          <article class="card card-hover h-100 overflow-hidden">
            <img v-if="categoria.imagenUrl" :src="assetUrl(categoria.imagenUrl)" alt="" class="card-img-top cover-image" />
            <div v-else class="cover-image d-flex align-items-center justify-content-center bg-light">
              <i class="bi bi-tag fs-2 text-secondary"></i>
            </div>
            <div class="card-body d-flex flex-column">
              <h3 class="card-title text-truncate">{{ categoria.nombre }}</h3>
              <span class="badge-soft mb-3 align-self-start"
                :class="categoria.estado ? 'badge-soft--muted' : 'badge-soft--success'">
                {{ categoria.estado ? 'Inactiva' : 'Activa' }}
              </span>
              <div class="d-flex gap-2 mt-auto">
                <button type="button" class="btn btn-sm btn-outline-primary flex-fill" @click="abrirModalEditar(categoria)">
                  <i class="bi bi-pencil me-1"></i> Editar
                </button>
                <button type="button" class="btn btn-sm btn-outline-danger flex-fill" @click="abrirModalEliminar(categoria)">
                  <i class="bi bi-trash me-1"></i> Eliminar
                </button>
              </div>
            </div>
          </article>
        </div>
      </div>
    </section>

    <!-- Crear / editar -->
    <div ref="modalCategoriaRef" class="modal fade" tabindex="-1" aria-labelledby="modalCategoriaLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <form @submit.prevent="guardarCategoria" enctype="multipart/form-data">
            <div class="modal-header">
              <h5 id="modalCategoriaLabel" class="modal-title">
                <i class="bi me-2" :class="esEdicion ? 'bi-pencil' : 'bi-plus-lg'"></i>
                {{ esEdicion ? 'Editar categoría' : 'Nueva categoría' }}
              </h5>
              <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModal"></button>
            </div>
            <div class="modal-body">
              <div class="mb-3">
                <label class="form-label" for="nombre">Nombre</label>
                <input id="nombre" v-model="form.nombre" type="text" class="form-control" required maxlength="30"
                  placeholder="Nombre de la categoría" />
              </div>
              <div class="mb-3">
                <label class="form-label" for="imagen">Imagen</label>
                <input id="imagen" type="file" class="form-control" accept="image/*" @change="cambiarImagen" />
              </div>
              <div v-if="previewImagen" class="image-preview">
                <img :src="previewImagen" alt="Vista previa de la categoría" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-outline-secondary" @click="cerrarModal">Cancelar</button>
              <button type="submit" class="btn btn-primary">{{ esEdicion ? 'Guardar cambios' : 'Crear categoría' }}</button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Eliminar -->
    <div ref="modalEliminarRef" class="modal fade" tabindex="-1" aria-labelledby="modalEliminarCatLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalEliminarCatLabel" class="modal-title text-danger">
              <i class="bi bi-exclamation-triangle me-2"></i> Confirmar eliminación
            </h5>
            <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarModalEliminar"></button>
          </div>
          <div class="modal-body">
            <p class="mb-0">¿Eliminar la categoría <strong>{{ categoriaEliminar.nombre }}</strong>?</p>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" @click="cerrarModalEliminar">Cancelar</button>
            <button type="button" class="btn btn-danger" @click="confirmarEliminarCategoria">Eliminar</button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
