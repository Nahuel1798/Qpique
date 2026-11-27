<script setup>
import { computed, onMounted, onBeforeUnmount, reactive, ref, watch } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'

const clientes = ref([])
const searchString = ref('')
const page = ref(1)
const pageSize = ref(6)
const total = ref(0)
const cargando = ref(false)
const guardando = ref(false)

const errorMensaje = ref('')
const exitoMensaje = ref('')
let tiempoError = null
let tiempoExito = null

const clienteNuevo = reactive({ nombre: '', apellido: '', telefono: '', email: '' })
const clienteEdit = reactive({ id: 0, nombre: '', apellido: '', telefono: '', email: '' })
const clienteEliminar = ref(null)

const modalCrearEl = ref(null)
const modalEditarEl = ref(null)
const modalEliminarEl = ref(null)
let modalCrear = null
let modalEditar = null
let modalEliminar = null

const totalPages = computed(() => Math.max(1, Math.ceil(total.value / pageSize.value)))

let ultimaConsulta = 0

function mostrarError(mensaje) {
  exitoMensaje.value = ''
  errorMensaje.value = mensaje
  clearTimeout(tiempoError)
  tiempoError = setTimeout(() => (errorMensaje.value = ''), 5000)
}

function mostrarExito(mensaje) {
  errorMensaje.value = ''
  exitoMensaje.value = mensaje
  clearTimeout(tiempoExito)
  tiempoExito = setTimeout(() => (exitoMensaje.value = ''), 4000)
}

async function traerClientes() {
  const consulta = ++ultimaConsulta
  cargando.value = true
  try {
    const { data } = await api.get('/api/ClientesApi/Paginado', {
      params: { page: page.value, pageSize: pageSize.value, search: searchString.value }
    })
    if (consulta !== ultimaConsulta) return
    clientes.value = data.clientes || []
    total.value = data.total || 0
    if (page.value > totalPages.value) page.value = totalPages.value
  } catch (err) {
    if (consulta !== ultimaConsulta) return
    clientes.value = []
    total.value = 0
    mostrarError('Error al cargar clientes: ' + errorMessage(err))
  } finally {
    if (consulta === ultimaConsulta) cargando.value = false
  }
}

watch(searchString, () => {
  page.value = 1
  traerClientes()
})

watch(page, () => traerClientes())

function cambiarPagina(nuevaPagina) {
  if (nuevaPagina >= 1 && nuevaPagina <= totalPages.value) {
    page.value = nuevaPagina
  }
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function abrirCrear() {
  Object.assign(clienteNuevo, { nombre: '', apellido: '', telefono: '', email: '' })
  modalCrear?.show()
}

function abrirEditar(cliente) {
  Object.assign(clienteEdit, {
    id: cliente.id,
    nombre: cliente.nombre || '',
    apellido: cliente.apellido || '',
    telefono: cliente.telefono || '',
    email: cliente.email || ''
  })
  modalEditar?.show()
}

function alCerrarCrear() {
  Object.assign(clienteNuevo, { nombre: '', apellido: '', telefono: '', email: '' })
}

function alCerrarEditar() {
  Object.assign(clienteEdit, { id: 0, nombre: '', apellido: '', telefono: '', email: '' })
}

function confirmarEliminar(cliente) {
  clienteEliminar.value = cliente
  modalEliminar?.show()
}

function alCerrarEliminar() {
  clienteEliminar.value = null
}

function validarCliente(cliente) {
  if (!cliente.nombre?.trim() || !cliente.apellido?.trim()) {
    mostrarError('El nombre y el apellido son obligatorios.')
    return false
  }
  return true
}

async function crearCliente() {
  if (guardando.value || !validarCliente(clienteNuevo)) return
  guardando.value = true
  try {
    await api.post('/api/ClientesApi', {
      nombre: clienteNuevo.nombre.trim(),
      apellido: clienteNuevo.apellido.trim(),
      telefono: clienteNuevo.telefono || '',
      email: clienteNuevo.email || ''
    })
    modalCrear?.hide()
    await traerClientes()
    mostrarExito('✅ Cliente creado exitosamente.')
  } catch (err) {
    mostrarError('Error al crear cliente: ' + errorMessage(err))
  } finally {
    guardando.value = false
  }
}

async function guardarCambios() {
  if (guardando.value || !validarCliente(clienteEdit)) return
  guardando.value = true
  try {
    await api.put(`/api/ClientesApi/${clienteEdit.id}`, {
      id: clienteEdit.id,
      nombre: clienteEdit.nombre.trim(),
      apellido: clienteEdit.apellido.trim(),
      telefono: clienteEdit.telefono || '',
      email: clienteEdit.email || ''
    })
    modalEditar?.hide()
    await traerClientes()
    mostrarExito('✅ Cambios guardados correctamente.')
  } catch (err) {
    mostrarError('Error guardando cambios: ' + errorMessage(err))
  } finally {
    guardando.value = false
  }
}

async function eliminarCliente() {
  if (!clienteEliminar.value || guardando.value) return
  guardando.value = true
  try {
    await api.delete(`/api/ClientesApi/${clienteEliminar.value.id}`)
    modalEliminar?.hide()
    await traerClientes()
    mostrarExito('✅ Cliente eliminado correctamente.')
  } catch (err) {
    mostrarError('Error eliminando cliente: ' + errorMessage(err))
  } finally {
    guardando.value = false
  }
}

onMounted(() => {
  if (window.bootstrap?.Modal) {
    modalCrear = new window.bootstrap.Modal(modalCrearEl.value)
    modalEditar = new window.bootstrap.Modal(modalEditarEl.value)
    modalEliminar = new window.bootstrap.Modal(modalEliminarEl.value)
  }
  traerClientes()
})

onBeforeUnmount(() => {
  clearTimeout(tiempoError)
  clearTimeout(tiempoExito)
  modalCrear?.dispose()
  modalEditar?.dispose()
  modalEliminar?.dispose()
})
</script>

<template>
  <div class="container-fluid py-4">
    <!-- Notificaciones -->
    <div class="toast-container position-fixed top-0 end-0 p-3" style="z-index: 1080;">
      <div v-if="errorMensaje" class="toast align-items-center text-bg-danger border-0 show" role="alert">
        <div class="d-flex">
          <div class="toast-body">{{ errorMensaje }}</div>
          <button type="button" class="btn-close btn-close-white me-2 m-auto" aria-label="Cerrar"
            @click="errorMensaje = ''"></button>
        </div>
      </div>
      <div v-if="exitoMensaje" class="toast align-items-center text-bg-success border-0 show" role="alert">
        <div class="d-flex">
          <div class="toast-body">{{ exitoMensaje }}</div>
          <button type="button" class="btn-close btn-close-white me-2 m-auto" aria-label="Cerrar"
            @click="exitoMensaje = ''"></button>
        </div>
      </div>
    </div>

    <div class="contenido-glass">
      <!-- Crear cliente -->
      <div class="mb-3 d-flex justify-content-between align-items-center flex-wrap gap-2">
        <h2 class="mb-0 d-flex align-items-center">
          <i class="bi bi-box-seam me-2"></i> Administrar Clientes
        </h2>
        <button class="btn btn-outline-success d-flex align-items-center gap-2" type="button" @click="abrirCrear">
          <i class="bi bi-plus-circle"></i>Nuevo Cliente
        </button>
      </div>

      <!-- Buscador -->
      <div class="mb-3">
        <input v-model="searchString" type="search" class="form-control"
          placeholder="Buscar por nombre o apellido..." aria-label="Buscar clientes" />
      </div>

      <div v-if="cargando" class="text-center py-5" role="status">
        <div class="spinner-border text-primary" role="status"></div>
        <p class="text-muted mt-2 mb-0">Cargando clientes...</p>
      </div>

      <template v-else>
        <!-- Grid de Clientes en Cards -->
        <div v-if="clientes.length" class="row row-cols-1 row-cols-md-2 row-cols-lg-3 g-4">
          <div v-for="cliente in clientes" :key="cliente.id" class="col">
            <div class="card h-100 shadow rounded-4 border-0 p-3 bg-light">
              <div class="card-body d-flex flex-column align-items-center text-center">
                <img :src="assetUrl(cliente.avatar)" alt="Avatar" class="rounded-circle mb-4 shadow"
                  style="width: 110px; height: 110px; object-fit: cover;" />
                <h4 class="fw-bold text-primary mb-2">{{ cliente.nombre }} {{ cliente.apellido }}</h4>
                <p class="text-muted mb-1 fs-6"><i class="bi bi-telephone me-2"></i>{{ cliente.telefono || 'Sin teléfono' }}</p>
                <p class="text-muted mb-3 fs-6"><i class="bi bi-envelope me-2"></i>{{ cliente.email || 'Sin email' }}</p>
              </div>
              <div class="card-footer border-0 bg-transparent d-flex justify-content-around pt-0">
                <button class="btn btn-outline-primary px-4 py-1" type="button" @click="abrirEditar(cliente)">
                  <i class="bi bi-pencil me-1"></i>Editar
                </button>
                <button class="btn btn-outline-danger px-4 py-1" type="button" @click="confirmarEliminar(cliente)">
                  <i class="bi bi-trash me-1"></i>Eliminar
                </button>
              </div>
            </div>
          </div>
        </div>

        <div v-else class="text-center py-5 text-muted">
          <i class="bi bi-people fs-1 d-block mb-2"></i>
          <p class="mb-0">No se encontraron clientes.</p>
        </div>

        <!-- Paginación -->
        <nav v-if="totalPages > 0" aria-label="Paginación" class="mt-4">
          <p class="text-center text-muted small mb-2">
            {{ total }} cliente{{ total === 1 ? '' : 's' }} · Página {{ page }} de {{ totalPages }}
          </p>
          <ul class="pagination justify-content-center flex-wrap">
            <li class="page-item" :class="{ disabled: page === 1 }">
              <a class="page-link" href="#" @click.prevent="cambiarPagina(page - 1)">Anterior</a>
            </li>
            <li v-for="n in totalPages" :key="n" class="page-item" :class="{ active: n === page }">
              <a class="page-link" href="#" @click.prevent="cambiarPagina(n)">{{ n }}</a>
            </li>
            <li class="page-item" :class="{ disabled: page === totalPages }">
              <a class="page-link" href="#" @click.prevent="cambiarPagina(page + 1)">Siguiente</a>
            </li>
          </ul>
        </nav>
      </template>
    </div>

    <!-- Modal Crear -->
    <div ref="modalCrearEl" class="modal fade" tabindex="-1" role="dialog" aria-labelledby="modalCrearTitulo"
      aria-hidden="true" @hidden.bs.modal="alCerrarCrear">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content border-0 rounded-4 shadow">
          <form @submit.prevent="crearCliente">
            <div class="modal-header bg-success text-white">
              <h5 id="modalCrearTitulo" class="modal-title">➕ Nuevo Cliente</h5>
              <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal" aria-label="Cerrar"></button>
            </div>
            <div class="modal-body">
              <div class="mb-3">
                <label class="form-label" for="crearNombre">Nombre</label>
                <input id="crearNombre" v-model="clienteNuevo.nombre" class="form-control" placeholder="Nombre..." required />
              </div>
              <div class="mb-3">
                <label class="form-label" for="crearApellido">Apellido</label>
                <input id="crearApellido" v-model="clienteNuevo.apellido" class="form-control" placeholder="Apellido..." required />
              </div>
              <div class="mb-3">
                <label class="form-label" for="crearTelefono">Teléfono</label>
                <input id="crearTelefono" v-model="clienteNuevo.telefono" class="form-control" placeholder="Opcional..." />
              </div>
              <div class="mb-3">
                <label class="form-label" for="crearEmail">Email</label>
                <input id="crearEmail" v-model="clienteNuevo.email" type="email" class="form-control" placeholder="Opcional..." />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancelar</button>
              <button type="submit" class="btn btn-success" :disabled="guardando">
                <span v-if="guardando" class="spinner-border spinner-border-sm me-2" role="status"></span>Crear
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Modal Editar -->
    <div ref="modalEditarEl" class="modal fade" tabindex="-1" role="dialog" aria-labelledby="modalEditarTitulo"
      aria-hidden="true" @hidden.bs.modal="alCerrarEditar">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content border-0 rounded-4 shadow">
          <form @submit.prevent="guardarCambios">
            <div class="modal-header border-bottom-0 bg-light rounded-top-4">
              <h5 id="modalEditarTitulo" class="modal-title">✏️ Editar Cliente</h5>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
            </div>
            <div class="modal-body">
              <div class="mb-3">
                <label class="form-label" for="editarNombre">Nombre</label>
                <input id="editarNombre" v-model="clienteEdit.nombre" class="form-control" required />
              </div>
              <div class="mb-3">
                <label class="form-label" for="editarApellido">Apellido</label>
                <input id="editarApellido" v-model="clienteEdit.apellido" class="form-control" required />
              </div>
              <div class="mb-3">
                <label class="form-label" for="editarTelefono">Teléfono</label>
                <input id="editarTelefono" v-model="clienteEdit.telefono" class="form-control" />
              </div>
              <div class="mb-3">
                <label class="form-label" for="editarEmail">Email</label>
                <input id="editarEmail" v-model="clienteEdit.email" type="email" class="form-control" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancelar</button>
              <button type="submit" class="btn btn-primary" :disabled="guardando">
                <span v-if="guardando" class="spinner-border spinner-border-sm me-2" role="status"></span>Guardar
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Modal Eliminar -->
    <div ref="modalEliminarEl" class="modal fade" tabindex="-1" role="dialog" aria-labelledby="modalEliminarTitulo"
      aria-hidden="true" @hidden.bs.modal="alCerrarEliminar">
      <div class="modal-dialog modal-sm">
        <div class="modal-content">
          <div class="modal-header bg-danger text-white">
            <h5 id="modalEliminarTitulo" class="modal-title">Confirmar Eliminación</h5>
            <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal" aria-label="Cerrar"></button>
          </div>
          <div class="modal-body">
            <p>¿Eliminar cliente <strong>{{ clienteEliminar?.nombre }} {{ clienteEliminar?.apellido }}</strong>?</p>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancelar</button>
            <button type="button" class="btn btn-danger" :disabled="guardando" @click="eliminarCliente">Eliminar</button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.modal {
  background-color: rgba(0, 0, 0, 0.5);
}

.modal.show {
  display: block;
}
</style>
