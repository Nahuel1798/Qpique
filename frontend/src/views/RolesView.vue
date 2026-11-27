<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'

const usuarios = ref([])
const searchString = ref('')
const rolesDisponibles = ref(['Administrador', 'Empleado'])
const misRoles = ref([])

const cargando = ref(true)
const error = ref('')
const mensaje = ref('')

const usuarioEdit = reactive({ id: '', nombre: '', apellido: '', email: '', nuevoRol: '' })
const usuarioAvatar = ref(null)
const usuarioEliminar = ref(null)
const selectedFile = ref(null)
const avatarPreview = ref(null)

const page = ref(1)
const pageSize = ref(6)
const total = ref(0)
const totalPages = computed(() => Math.max(1, Math.ceil(total.value / pageSize.value)))

const modalEditarRef = ref(null)
const modalAvatarRef = ref(null)
const modalEliminarRef = ref(null)
let modalEditar, modalAvatar, modalEliminar

function limpiarPreview() {
  if (avatarPreview.value && avatarPreview.value.startsWith('blob:')) {
    URL.revokeObjectURL(avatarPreview.value)
  }
  avatarPreview.value = null
}

async function traerUsuarios() {
  cargando.value = true
  error.value = ''
  try {
    const params = new URLSearchParams()
    if (searchString.value.trim()) params.append('searchString', searchString.value.trim())
    params.append('page', page.value)
    params.append('pageSize', pageSize.value)

    const { data } = await api.get(`/api/RolesApi?${params.toString()}`)
    // El endpoint pagina y devuelve { total, usuarios }; se acepta también un array plano.
    const esArray = Array.isArray(data)
    let lista = esArray ? data : (data.usuarios || [])
    if (esArray) {
      const inicio = (page.value - 1) * pageSize.value
      lista = lista.slice(inicio, inicio + pageSize.value)
    }

    total.value = esArray ? data.length : (data.total || 0)
    usuarios.value = lista.map(u => ({
      ...u,
      avatar: u.avatar || null,
      nuevoRol: u.roles?.length ? u.roles[0] : null
    }))
  } catch (err) {
    error.value = errorMessage(err)
    usuarios.value = []
    total.value = 0
  } finally {
    cargando.value = false
  }
}

function resetPageAndFetch() {
  if (page.value !== 1) {
    page.value = 1
  } else {
    traerUsuarios()
  }
}

watch(page, () => traerUsuarios())

function cambiarPagina(nuevaPagina) {
  if (nuevaPagina >= 1 && nuevaPagina <= totalPages.value) {
    page.value = nuevaPagina
  }
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

async function abrirEditar(usuario) {
  mensaje.value = ''
  error.value = ''
  Object.assign(usuarioEdit, {
    id: usuario.id,
    nombre: usuario.nombre || '',
    apellido: usuario.apellido || '',
    email: usuario.email || '',
    nuevoRol: usuario.roles?.[0] || rolesDisponibles.value[0] || ''
  })
  modalEditar?.show()

  try {
    const { data } = await api.get(`/api/RolesApi/${usuario.id}`)
    if (usuarioEdit.id === data.id) {
      Object.assign(usuarioEdit, {
        nombre: data.nombre || '',
        apellido: data.apellido || '',
        email: data.email || '',
        nuevoRol: data.roles?.[0] || usuarioEdit.nuevoRol
      })
    }
  } catch (err) {
    error.value = errorMessage(err)
  }
}

function cerrarEditar() {
  modalEditar?.hide()
  for (const clave of Object.keys(usuarioEdit)) delete usuarioEdit[clave]
}

async function guardarCambios() {
  error.value = ''
  const { id, nombre, apellido, email, nuevoRol } = usuarioEdit
  try {
    await api.put(`/api/RolesApi/${id}`, { id, nombre, apellido, email, nuevoRol })
    cerrarEditar()
    await traerUsuarios()
    mensaje.value = 'Usuario actualizado'
  } catch (err) {
    error.value = errorMessage(err)
  }
}

function abrirAvatar(usuario) {
  mensaje.value = ''
  error.value = ''
  usuarioAvatar.value = usuario
  selectedFile.value = null
  limpiarPreview()
  modalAvatar?.show()
}

function cerrarAvatar() {
  modalAvatar?.hide()
  usuarioAvatar.value = null
  selectedFile.value = null
  limpiarPreview()
}

function onFileChange(event) {
  limpiarPreview()
  const file = event.target.files?.[0] || null
  selectedFile.value = file
  if (file) avatarPreview.value = URL.createObjectURL(file)
}

async function guardarAvatar() {
  error.value = ''
  if (!selectedFile.value) {
    error.value = 'Selecciona un archivo primero'
    return
  }
  try {
    const formData = new FormData()
    formData.append('file', selectedFile.value)
    await api.post(`/api/RolesApi/${usuarioAvatar.value.id}/avatar`, formData)
    cerrarAvatar()
    await traerUsuarios()
    mensaje.value = 'Avatar actualizado'
  } catch (err) {
    error.value = errorMessage(err)
  }
}

function confirmarEliminar(usuario) {
  mensaje.value = ''
  error.value = ''
  usuarioEliminar.value = usuario
  modalEliminar?.show()
}

function cerrarEliminar() {
  modalEliminar?.hide()
  usuarioEliminar.value = null
}

async function eliminarUsuario() {
  error.value = ''
  if (!usuarioEliminar.value) return
  try {
    await api.delete(`/api/RolesApi/${usuarioEliminar.value.id}`)
    cerrarEliminar()
    await traerUsuarios()
    mensaje.value = 'Usuario eliminado'
  } catch (err) {
    error.value = errorMessage(err)
  }
}

onMounted(async () => {
  if (window.bootstrap) {
    modalEditar = new window.bootstrap.Modal(modalEditarRef.value)
    modalAvatar = new window.bootstrap.Modal(modalAvatarRef.value)
    modalEliminar = new window.bootstrap.Modal(modalEliminarRef.value)
  }

  await traerUsuarios()

  try {
    const { data } = await api.get('/api/RolesApi/roles')
    if (Array.isArray(data) && data.length) rolesDisponibles.value = data
  } catch (err) {
    error.value = errorMessage(err)
  }

  try {
    const { data } = await api.get('/api/UserInfo/roles')
    misRoles.value = Array.isArray(data) ? data : []
  } catch {
    // Los roles del usuario no son imprescindibles para listar los usuarios.
  }
})

onBeforeUnmount(() => {
  limpiarPreview()
  modalEditar?.dispose()
  modalAvatar?.dispose()
  modalEliminar?.dispose()
})
</script>

<template>
  <div class="container-fluid py-4">
    <div class="contenido-glass">
      <h2 class="mb-4">
        <i class="bi bi-shield-lock me-2"></i> Administrar Usuarios y Roles
        <span v-if="misRoles.length" class="badge bg-info ms-2">{{ misRoles.join(', ') }}</span>
      </h2>

      <div v-if="mensaje" class="alert alert-success py-2">{{ mensaje }}</div>
      <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

      <!-- Buscador -->
      <div class="mb-3">
        <input v-model="searchString" @input="resetPageAndFetch" class="form-control"
          placeholder="Buscar por nombre o apellido..." />
      </div>

      <div v-if="cargando" class="text-center my-5">
        <div class="spinner-border text-primary" role="status">
          <span class="visually-hidden">Cargando...</span>
        </div>
      </div>

      <template v-else>
        <!-- Grid de Usuarios en Cards -->
        <div v-if="usuarios.length" class="row row-cols-1 row-cols-md-2 row-cols-lg-3 g-4">
          <div class="col" v-for="usuario in usuarios" :key="usuario.id">
            <div class="card h-100 shadow rounded-4 border-0 p-4 bg-light">
              <div class="card-body d-flex flex-column align-items-center text-center">
                <img :src="assetUrl(usuario.avatar)" alt="Avatar" class="rounded-circle mb-4 shadow"
                  style="width: 110px; height: 110px; object-fit: cover;" />
                <h4 class="fw-bold text-primary mb-1">{{ usuario.nombre }} {{ usuario.apellido }}</h4>
                <p class="text-muted fs-6 mb-2"><i class="bi bi-envelope me-2"></i>{{ usuario.email }}</p>
                <span class="badge bg-primary fs-6 px-3 py-2">{{ (usuario.roles || []).join(', ') }}</span>
              </div>
              <div class="card-footer border-0 bg-transparent d-flex justify-content-around pt-3">
                <button class="btn btn-outline-primary px-4 py-1" @click="abrirEditar(usuario)">
                  <i class="bi bi-pencil me-1"></i>Editar
                </button>
                <button class="btn btn-outline-warning px-4 py-1" @click="abrirAvatar(usuario)">
                  <i class="bi bi-image me-1"></i>Avatar
                </button>
                <button class="btn btn-outline-danger px-4 py-1" @click="confirmarEliminar(usuario)">
                  <i class="bi bi-trash me-1"></i>Eliminar
                </button>
              </div>
            </div>
          </div>
        </div>

        <div v-else class="alert alert-info text-center">
          No se encontraron usuarios.
        </div>

        <!-- Paginación -->
        <nav aria-label="Paginacion" class="mt-4" v-if="total > 0">
          <ul class="pagination justify-content-center">
            <li class="page-item" :class="{ disabled: page === 1 }">
              <a class="page-link" href="#" @click.prevent="cambiarPagina(page - 1)">Anterior</a>
            </li>
            <li class="page-item" v-for="n in totalPages" :key="n" :class="{ active: n === page }">
              <a class="page-link" href="#" @click.prevent="cambiarPagina(n)">{{ n }}</a>
            </li>
            <li class="page-item" :class="{ disabled: page === totalPages }">
              <a class="page-link" href="#" @click.prevent="cambiarPagina(page + 1)">Siguiente</a>
            </li>
          </ul>
        </nav>
      </template>
    </div>

    <!-- Modal Editar -->
    <div class="modal fade" id="modalEditarUsuario" tabindex="-1" aria-hidden="true" ref="modalEditarRef">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content border-0 rounded-4 shadow">
          <form @submit.prevent="guardarCambios">
            <div class="modal-header">
              <h5 class="modal-title">Editar Usuario</h5>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"
                @click="cerrarEditar"></button>
            </div>
            <div class="modal-body">
              <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>
              <div class="mb-3">
                <label class="form-label" for="editNombre">Nombre</label>
                <input id="editNombre" v-model="usuarioEdit.nombre" class="form-control" required />
              </div>
              <div class="mb-3">
                <label class="form-label" for="editApellido">Apellido</label>
                <input id="editApellido" v-model="usuarioEdit.apellido" class="form-control" required />
              </div>
              <div class="mb-3">
                <label class="form-label" for="editEmail">Email</label>
                <input id="editEmail" v-model="usuarioEdit.email" type="email" class="form-control" required />
              </div>
              <div class="mb-3">
                <label class="form-label" for="editRol">Rol</label>
                <select id="editRol" v-model="usuarioEdit.nuevoRol" class="form-select" required>
                  <option v-for="rol in rolesDisponibles" :key="rol" :value="rol">{{ rol }}</option>
                </select>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" data-bs-dismiss="modal"
                @click="cerrarEditar">Cancelar</button>
              <button type="submit" class="btn btn-primary">Guardar</button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Modal Cambiar Avatar -->
    <div class="modal fade" id="modalAvatarUsuario" tabindex="-1" aria-hidden="true" ref="modalAvatarRef">
      <div class="modal-dialog">
        <div class="modal-content">
          <form @submit.prevent="guardarAvatar" enctype="multipart/form-data">
            <div class="modal-header">
              <h5 class="modal-title">Cambiar Avatar</h5>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"
                @click="cerrarAvatar"></button>
            </div>
            <div class="modal-body">
              <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>
              <div class="mb-3">
                <input type="file" @change="onFileChange" accept="image/*" class="form-control" required />
              </div>
              <div v-if="avatarPreview" class="mb-3">
                <img :src="avatarPreview" alt="Preview Avatar" class="img-thumbnail" style="max-height: 200px;" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" data-bs-dismiss="modal"
                @click="cerrarAvatar">Cancelar</button>
              <button type="submit" class="btn btn-primary" :disabled="!selectedFile">Subir</button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Modal Eliminar -->
    <div class="modal fade" id="modalEliminarUsuario" tabindex="-1" aria-hidden="true" ref="modalEliminarRef">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content border-0 rounded-4 shadow">
          <div class="modal-header">
            <h5 class="modal-title text-danger">Confirmar Eliminación</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"
              @click="cerrarEliminar"></button>
          </div>
          <div class="modal-body">
            <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>
            <p>¿Eliminar usuario <strong>{{ usuarioEliminar?.nombre }} {{ usuarioEliminar?.apellido }}</strong>?</p>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" data-bs-dismiss="modal" @click="cerrarEliminar">Cancelar</button>
            <button class="btn btn-danger" @click="eliminarUsuario">Eliminar</button>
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
