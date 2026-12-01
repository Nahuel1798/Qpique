<script setup>
import { computed, onMounted, onBeforeUnmount, reactive, ref, watch } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'
import EmptyState from '../components/EmptyState.vue'

const toast = useToasts()

const clientes = ref([])
const searchString = ref('')
const page = ref(1)
const pageSize = ref(6)
const total = ref(0)
const cargando = ref(false)
const guardando = ref(false)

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

function mostrarError(mensaje) { toast.error(mensaje) }
function mostrarExito(mensaje) { toast.success(mensaje) }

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

watch(searchString, () => { page.value = 1; traerClientes() })
watch(page, () => traerClientes())

function cambiarPagina(nuevaPagina) {
  if (nuevaPagina >= 1 && nuevaPagina <= totalPages.value) page.value = nuevaPagina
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

function alCerrarEliminar() { clienteEliminar.value = null }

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
    mostrarExito('Cliente creado correctamente.')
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
    mostrarExito('Cambios guardados correctamente.')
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
    mostrarExito('Cliente eliminado correctamente.')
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
  modalCrear?.dispose()
  modalEditar?.dispose()
  modalEliminar?.dispose()
})
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Base de clientes" title="Clientes" icon="bi bi-people"
      subtitle="Buscá, agregá y mantené los datos de tus clientes.">
      <template #actions>
        <button type="button" class="btn btn-primary" @click="abrirCrear">
          <i class="bi bi-person-plus me-1"></i> Nuevo cliente
        </button>
      </template>
    </PageHeader>

    <section class="panel">
      <div class="search-field mb-4 max-w-420">
        <i class="bi bi-search"></i>
        <input v-model="searchString" type="search" class="form-control" placeholder="Buscar por nombre o apellido..."
          aria-label="Buscar clientes" />
      </div>

      <div v-if="cargando" class="text-center py-5" role="status">
        <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
        <p class="text-muted mt-3 mb-0">Cargando clientes...</p>
      </div>

      <EmptyState v-else-if="!clientes.length" icon="bi-people" title="Sin clientes"
        :text="searchString ? 'No encontramos clientes con esa búsqueda.' : 'Todavía no hay clientes cargados.'" />

      <div v-else class="row g-4">
        <div v-for="cliente in clientes" :key="cliente.id" class="col-md-6 col-xl-4">
          <article class="card card-hover h-100">
            <div class="card-body text-center d-flex flex-column">
              <img :src="assetUrl(cliente.avatar)" alt="" class="avatar-lg mb-3" />
              <h3 class="card-title">{{ cliente.nombre }} {{ cliente.apellido }}</h3>
              <p class="card-text small mb-1"><i class="bi bi-telephone me-2 text-muted"></i>{{ cliente.telefono || 'Sin teléfono' }}</p>
              <p class="card-text small mb-3"><i class="bi bi-envelope me-2 text-muted"></i>{{ cliente.email || 'Sin email' }}</p>
              <div class="d-flex gap-2 mt-auto">
                <button type="button" class="btn btn-sm btn-outline-primary flex-fill" @click="abrirEditar(cliente)">
                  <i class="bi bi-pencil me-1"></i> Editar
                </button>
                <button type="button" class="btn btn-sm btn-outline-danger flex-fill" @click="confirmarEliminar(cliente)">
                  <i class="bi bi-trash me-1"></i> Eliminar
                </button>
              </div>
            </div>
          </article>
        </div>
      </div>

      <nav v-if="total > 0" aria-label="Paginación de clientes" class="mt-4 d-flex flex-column align-items-center gap-2">
        <span class="text-muted small">{{ total }} cliente{{ total === 1 ? '' : 's' }} · Página {{ page }} de {{ totalPages }}</span>
        <ul class="pagination flex-wrap justify-content-center mb-0">
          <li class="page-item" :class="{ disabled: page === 1 }">
            <button class="page-link" type="button" @click="cambiarPagina(page - 1)">Anterior</button>
          </li>
          <li v-for="n in totalPages" :key="n" class="page-item" :class="{ active: n === page }">
            <button class="page-link" type="button" @click="cambiarPagina(n)">{{ n }}</button>
          </li>
          <li class="page-item" :class="{ disabled: page === totalPages }">
            <button class="page-link" type="button" @click="cambiarPagina(page + 1)">Siguiente</button>
          </li>
        </ul>
      </nav>
    </section>

    <!-- Crear -->
    <div ref="modalCrearEl" class="modal fade" tabindex="-1" aria-labelledby="modalCrearTitulo" aria-hidden="true"
      @hidden.bs.modal="alCerrarCrear">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <form @submit.prevent="crearCliente">
            <div class="modal-header">
              <h5 id="modalCrearTitulo" class="modal-title"><i class="bi bi-person-plus me-2"></i>Nuevo cliente</h5>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
            </div>
            <div class="modal-body">
              <div class="row g-3">
                <div class="col-md-6">
                  <label class="form-label" for="crearNombre">Nombre</label>
                  <input id="crearNombre" v-model="clienteNuevo.nombre" class="form-control" placeholder="Nombre" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="crearApellido">Apellido</label>
                  <input id="crearApellido" v-model="clienteNuevo.apellido" class="form-control" placeholder="Apellido" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="crearTelefono">Teléfono</label>
                  <input id="crearTelefono" v-model="clienteNuevo.telefono" class="form-control" placeholder="Opcional" />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="crearEmail">Email</label>
                  <input id="crearEmail" v-model="clienteNuevo.email" type="email" class="form-control" placeholder="Opcional" />
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Cancelar</button>
              <button type="submit" class="btn btn-primary" :disabled="guardando">
                <span v-if="guardando" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
                Crear cliente
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Editar -->
    <div ref="modalEditarEl" class="modal fade" tabindex="-1" aria-labelledby="modalEditarTitulo" aria-hidden="true"
      @hidden.bs.modal="alCerrarEditar">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <form @submit.prevent="guardarCambios">
            <div class="modal-header">
              <h5 id="modalEditarTitulo" class="modal-title"><i class="bi bi-pencil me-2"></i>Editar cliente</h5>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
            </div>
            <div class="modal-body">
              <div class="row g-3">
                <div class="col-md-6">
                  <label class="form-label" for="editarNombre">Nombre</label>
                  <input id="editarNombre" v-model="clienteEdit.nombre" class="form-control" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="editarApellido">Apellido</label>
                  <input id="editarApellido" v-model="clienteEdit.apellido" class="form-control" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="editarTelefono">Teléfono</label>
                  <input id="editarTelefono" v-model="clienteEdit.telefono" class="form-control" />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="editarEmail">Email</label>
                  <input id="editarEmail" v-model="clienteEdit.email" type="email" class="form-control" />
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Cancelar</button>
              <button type="submit" class="btn btn-primary" :disabled="guardando">
                <span v-if="guardando" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
                Guardar
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Eliminar -->
    <div ref="modalEliminarEl" class="modal fade" tabindex="-1" aria-labelledby="modalEliminarTitulo" aria-hidden="true"
      @hidden.bs.modal="alCerrarEliminar">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalEliminarTitulo" class="modal-title text-danger">
              <i class="bi bi-exclamation-triangle me-2"></i> Confirmar eliminación
            </h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
          </div>
          <div class="modal-body">
            <p class="mb-0">¿Eliminar el cliente <strong>{{ clienteEliminar?.nombre }} {{ clienteEliminar?.apellido }}</strong>?</p>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Cancelar</button>
            <button type="button" class="btn btn-danger" :disabled="guardando" @click="eliminarCliente">Eliminar</button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
