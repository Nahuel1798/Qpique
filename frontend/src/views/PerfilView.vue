<script setup>
import { onBeforeUnmount, reactive, ref } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'
import { auth } from '../stores/auth'
import { useToasts } from '../composables/useToasts'
import PageHeader from '../components/PageHeader.vue'

const toast = useToasts()
const user = auth.state.user || {}
const perfil = reactive({
  nombre: user.nombre || '',
  apellido: user.apellido || '',
  phoneNumber: user.phoneNumber || ''
})

const avatar = ref(null)
const avatarPreview = ref(null)
const guardando = ref(false)

const clave = reactive({ currentPassword: '', newPassword: '' })
const guardandoClave = ref(false)

function onAvatarChange(event) {
  if (avatarPreview.value) URL.revokeObjectURL(avatarPreview.value)
  avatar.value = event.target.files?.[0] || null
  avatarPreview.value = avatar.value ? URL.createObjectURL(avatar.value) : null
}

async function guardarPerfil() {
  guardando.value = true
  const datos = new FormData()
  datos.append('nombre', perfil.nombre)
  datos.append('apellido', perfil.apellido)
  datos.append('phoneNumber', perfil.phoneNumber || '')
  if (avatar.value) datos.append('avatar', avatar.value)
  try {
    const { data } = await api.put('/api/auth/profile', datos)
    auth.updateUser(data)
    avatar.value = null
    toast.success('Tu perfil fue actualizado correctamente.')
  } catch (err) {
    toast.error(errorMessage(err))
  } finally {
    guardando.value = false
  }
}

async function guardarClave() {
  guardandoClave.value = true
  try {
    const { data } = await api.post('/api/auth/change-password', clave)
    toast.success(data.message || 'Contraseña actualizada correctamente.')
    clave.currentPassword = ''
    clave.newPassword = ''
  } catch (err) {
    toast.error(errorMessage(err))
  } finally {
    guardandoClave.value = false
  }
}

onBeforeUnmount(() => {
  if (avatarPreview.value) URL.revokeObjectURL(avatarPreview.value)
})
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Mi cuenta" title="Mi perfil" subtitle="Actualizá tus datos personales y tu contraseña."
      icon="bi bi-person-circle" />

    <div class="row g-4 align-items-start">
      <div class="col-lg-7">
        <section class="panel">
          <h2 class="section-title">Datos personales</h2>
          <form @submit.prevent="guardarPerfil">
            <div class="d-flex align-items-center gap-3 mb-4 p-3 rounded-4 profile-summary">
              <img :src="avatarPreview || assetUrl(auth.state.user?.avatar)" alt="Avatar" class="avatar-lg" />
              <div>
                <div class="fw-semibold">{{ auth.state.user?.nombre }} {{ auth.state.user?.apellido }}</div>
                <div class="text-muted small">{{ auth.state.user?.email }}</div>
                <span class="badge-soft mt-2">{{ auth.state.user?.roles?.[0] || 'Empleado' }}</span>
              </div>
            </div>

            <div class="row g-3">
              <div class="col-md-6">
                <label class="form-label" for="nombre">Nombre</label>
                <input id="nombre" v-model="perfil.nombre" class="form-control" required maxlength="20" />
              </div>
              <div class="col-md-6">
                <label class="form-label" for="apellido">Apellido</label>
                <input id="apellido" v-model="perfil.apellido" class="form-control" required maxlength="20" />
              </div>
              <div class="col-md-6">
                <label class="form-label" for="phone">Teléfono</label>
                <input id="phone" v-model="perfil.phoneNumber" class="form-control" placeholder="Opcional" />
              </div>
              <div class="col-md-6">
                <label class="form-label" for="rol">Rol</label>
                <input id="rol" :value="auth.state.user?.roles?.[0] || 'Empleado'" class="form-control" disabled />
              </div>
              <div class="col-12">
                <label class="form-label" for="avatar">Cambiar avatar</label>
                <input id="avatar" type="file" accept="image/*" class="form-control" @change="onAvatarChange" />
              </div>
            </div>
            <button type="submit" class="btn btn-primary mt-4" :disabled="guardando">
              <span v-if="guardando" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
              Guardar cambios
            </button>
          </form>
        </section>
      </div>

      <div class="col-lg-5">
        <section class="panel">
          <h2 class="section-title">Seguridad</h2>
          <p class="text-muted small mb-4">Usá una contraseña larga y única para proteger tu cuenta.</p>
          <form @submit.prevent="guardarClave">
            <div class="mb-3">
              <label class="form-label" for="claveActual">Contraseña actual</label>
              <input id="claveActual" v-model="clave.currentPassword" type="password" class="form-control" required />
            </div>
            <div class="mb-3">
              <label class="form-label" for="claveNueva">Nueva contraseña</label>
              <input id="claveNueva" v-model="clave.newPassword" type="password" class="form-control"
                placeholder="Mínimo 8 caracteres" minlength="8" required />
            </div>
            <button type="submit" class="btn btn-outline-primary" :disabled="guardandoClave">
              <span v-if="guardandoClave" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
              Actualizar contraseña
            </button>
          </form>
        </section>
      </div>
    </div>
  </div>
</template>
