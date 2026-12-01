<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'
import EmptyState from '../components/EmptyState.vue'

const toast = useToasts()

const usuarios = ref([])
const searchString = ref('')
const rolesDisponibles = ref(['Administrador', 'Empleado'])
const misRoles = ref([])

const cargando = ref(true)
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
  if (avatarPreview.value?.startsWith('blob:')) URL.revokeObjectURL(avatarPreview.value)
  avatarPreview.value = null
}

async function traerUsuarios() {
  cargando.value = true
  try {
    const params = new URLSearchParams()
    if (searchString.value.trim()) params.append('searchString', searchString.value.trim())
    params.append('page', page.value)
    params.append('pageSize', pageSize.value)

    const { data } = await api.get(`/api/RolesApi?${params.toString()}`)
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
    toast.error(errorMessage(err))
    usuarios.value = []
    total.value = 0
  } finally {
    cargando.value = false
  }
}

function resetPageAndFetch() {
  if (page.value !== 1) page.value = 1
  else traerUsuarios()
}

watch(page, () => traerUsuarios())

function cambiarPagina(nuevaPagina) {
  if (nuevaPagina >= 1 && nuevaPagina <= totalPages.value) page.value = nuevaPagina
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

async function abrirEditar(usuario) {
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
    toast.error(errorMessage(err))
  }
}

function cerrarEditar() {
  modalEditar?.hide()
  for (const clave of Object.keys(usuarioEdit)) delete usuarioEdit[clave]
}

async function guardarCambios() {
  const { id, nombre, apellido, email, nuevoRol } = usuarioEdit
  try {
    await api.put(`/api/RolesApi/${id}`, { id, nombre, apellido, email, nuevoRol })
    cerrarEditar()
    await traerUsuarios()
    toast.success('Usuario actualizado correctamente.')
  } catch (err) {
    toast.error(errorMessage(err))
  }
}

function abrirAvatar(usuario) {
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
  if (!selectedFile.value) {
    toast.error('Seleccioná un archivo primero.')
    return
  }
  try {
    const formData = new FormData()
    formData.append('file', selectedFile.value)
    await api.post(`/api/RolesApi/${usuarioAvatar.value.id}/avatar`, formData)
    cerrarAvatar()
    await traerUsuarios()
    toast.success('Avatar actualizado correctamente.')
  } catch (err) {
    toast.error(errorMessage(err))
  }
}

function confirmarEliminar(usuario) {
  usuarioEliminar.value = usuario
  modalEliminar?.show()
}

function cerrarEliminar() {
  modalEliminar?.hide()
  usuarioEliminar.value = null
}

async function eliminarUsuario() {
  if (!usuarioEliminar.value) return
  try {
    await api.delete(`/api/RolesApi/${usuarioEliminar.value.id}`)
    cerrarEliminar()
    await traerUsuarios()
    toast.success('Usuario eliminado correctamente.')
  } catch (err) {
    toast.error(errorMessage(err))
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
    toast.error(errorMessage(err))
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
  <div class="stack-lg">
    <PageHeader eyebrow="Accesos" title="Usuarios y roles" icon="bi bi-shield-lock"
      subtitle="Gestioná cuentas, permisos y avatares del equipo.">
      <template #actions>
        <span v-if="misRoles.length" class="badge-soft">{{ misRoles.join(', ') }}</span>
      </template>
    </PageHeader>

    <section class="panel">
      <div class="search-field mb-4 max-w-420">
        <i class="bi bi-search"></i>
        <input v-model="searchString" type="search" class="form-control" placeholder="Buscar por nombre o apellido..."
          aria-label="Buscar usuarios" @input="resetPageAndFetch" />
      </div>

      <div v-if="cargando" class="text-center py-5" role="status">
        <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
      </div>

      <EmptyState v-else-if="!usuarios.length" icon="bi-people" title="Sin usuarios"
        :text="searchString ? 'No encontramos usuarios con esa búsqueda.' : 'Todavía no hay usuarios registrados.'" />

      <div v-else class="row g-4">
        <div v-for="usuario in usuarios" :key="usuario.id" class="col-md-6 col-xl-4">
          <article class="card card-hover h-100">
            <div class="card-body text-center d-flex flex-column">
              <img :src="assetUrl(usuario.avatar)" alt="" class="avatar-lg mb-3" />
              <h3 class="card-title">{{ usuario.nombre }} {{ usuario.apellido }}</h3>
              <p class="card-text small mb-2"><i class="bi bi-envelope me-1 text-muted"></i>{{ usuario.email }}</p>
              <span class="badge-soft align-self-center mb-3">{{ (usuario.roles || []).join(', ') }}</span>
              <div class="d-flex gap-2 mt-auto">
                <button type="button" class="btn btn-sm btn-outline-primary flex-fill" @click="abrirEditar(usuario)">
                  <i class="bi bi-pencil me-1"></i> Editar
                </button>
                <button type="button" class="btn btn-sm btn-outline-secondary flex-fill" @click="abrirAvatar(usuario)">
                  <i class="bi bi-image me-1"></i> Avatar
                </button>
                <button type="button" class="btn btn-sm btn-outline-danger flex-fill" @click="confirmarEliminar(usuario)">
                  <i class="bi bi-trash me-1"></i> Eliminar
                </button>
              </div>
            </div>
          </article>
        </div>
      </div>

      <nav v-if="total > 0" aria-label="Paginación de usuarios" class="mt-4 d-flex justify-content-center">
        <ul class="pagination flex-wrap">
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

    <!-- Editar usuario -->
    <div ref="modalEditarRef" class="modal fade" tabindex="-1" aria-labelledby="modalEditarUsuarioLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <form @submit.prevent="guardarCambios">
            <div class="modal-header">
              <h5 id="modalEditarUsuarioLabel" class="modal-title"><i class="bi bi-pencil me-2"></i>Editar usuario</h5>
              <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarEditar"></button>
            </div>
            <div class="modal-body">
              <div class="row g-3">
                <div class="col-md-6">
                  <label class="form-label" for="editNombre">Nombre</label>
                  <input id="editNombre" v-model="usuarioEdit.nombre" class="form-control" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label" for="editApellido">Apellido</label>
                  <input id="editApellido" v-model="usuarioEdit.apellido" class="form-control" required />
                </div>
                <div class="col-12">
                  <label class="form-label" for="editEmail">Email</label>
                  <input id="editEmail" v-model="usuarioEdit.email" type="email" class="form-control" required />
                </div>
                <div class="col-12">
                  <label class="form-label" for="editRol">Rol</label>
                  <select id="editRol" v-model="usuarioEdit.nuevoRol" class="form-select" required>
                    <option v-for="rol in rolesDisponibles" :key="rol" :value="rol">{{ rol }}</option>
                  </select>
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-outline-secondary" @click="cerrarEditar">Cancelar</button>
              <button type="submit" class="btn btn-primary">Guardar cambios</button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Avatar -->
    <div ref="modalAvatarRef" class="modal fade" tabindex="-1" aria-labelledby="modalAvatarUsuarioLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <form @submit.prevent="guardarAvatar" enctype="multipart/form-data">
            <div class="modal-header">
              <h5 id="modalAvatarUsuarioLabel" class="modal-title"><i class="bi bi-image me-2"></i>Cambiar avatar</h5>
              <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarAvatar"></button>
            </div>
            <div class="modal-body">
              <div class="mb-3">
                <label class="form-label" for="avatarUsuario">Imagen</label>
                <input id="avatarUsuario" type="file" class="form-control" accept="image/*" required @change="onFileChange" />
              </div>
              <div v-if="avatarPreview" class="image-preview">
                <img :src="avatarPreview" alt="Vista previa del avatar" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-outline-secondary" @click="cerrarAvatar">Cancelar</button>
              <button type="submit" class="btn btn-primary" :disabled="!selectedFile">Subir avatar</button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Eliminar -->
    <div ref="modalEliminarRef" class="modal fade" tabindex="-1" aria-labelledby="modalEliminarUsuarioLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <div class="modal-header">
            <h5 id="modalEliminarUsuarioLabel" class="modal-title text-danger">
              <i class="bi bi-exclamation-triangle me-2"></i> Confirmar eliminación
            </h5>
            <button type="button" class="btn-close" aria-label="Cerrar" @click="cerrarEliminar"></button>
          </div>
          <div class="modal-body">
            <p class="mb-0">¿Eliminar el usuario <strong>{{ usuarioEliminar?.nombre }} {{ usuarioEliminar?.apellido }}</strong>?</p>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" @click="cerrarEliminar">Cancelar</button>
            <button type="button" class="btn btn-danger" @click="eliminarUsuario">Eliminar</button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
