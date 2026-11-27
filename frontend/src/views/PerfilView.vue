<script setup>
import { reactive, ref } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'
import { auth } from '../stores/auth'

const user = auth.state.user || {}
const perfil = reactive({
  nombre: user.nombre || '',
  apellido: user.apellido || '',
  phoneNumber: user.phoneNumber || ''
})
const avatar = ref(null)
const mensaje = ref('')
const error = ref('')

const clave = reactive({ currentPassword: '', newPassword: '' })
const mensajeClave = ref('')
const errorClave = ref('')

async function guardarPerfil() {
  mensaje.value = ''
  error.value = ''
  const datos = new FormData()
  datos.append('nombre', perfil.nombre)
  datos.append('apellido', perfil.apellido)
  datos.append('phoneNumber', perfil.phoneNumber || '')
  if (avatar.value) datos.append('avatar', avatar.value)
  try {
    const { data } = await api.put('/api/auth/profile', datos)
    auth.updateUser(data)
    avatar.value = null
    mensaje.value = 'Tu perfil ha sido actualizado.'
  } catch (err) {
    error.value = errorMessage(err)
  }
}

async function guardarClave() {
  mensajeClave.value = ''
  errorClave.value = ''
  try {
    const { data } = await api.post('/api/auth/change-password', clave)
    mensajeClave.value = data.message || 'Contraseña actualizada correctamente.'
    clave.currentPassword = ''
    clave.newPassword = ''
  } catch (err) {
    errorClave.value = errorMessage(err)
  }
}
</script>

<template>
  <div class="row justify-content-center">
    <div class="col-lg-8">
      <h2 class="text-primary fw-bold mb-4"><i class="bi bi-person-circle me-2"></i>Mi perfil</h2>

      <div class="card shadow-sm mb-4">
        <div class="card-body">
          <div v-if="mensaje" class="alert alert-success">{{ mensaje }}</div>
          <div v-if="error" class="alert alert-danger">{{ error }}</div>

          <form @submit.prevent="guardarPerfil">
            <div class="text-center mb-3">
              <img :src="assetUrl(auth.state.user?.avatar)" alt="Avatar" class="rounded-circle shadow-sm object-fit-cover"
                width="100" height="100" />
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
                <input id="phone" v-model="perfil.phoneNumber" class="form-control" />
              </div>
              <div class="col-md-6">
                <label class="form-label" for="rol">Rol</label>
                <input id="rol" :value="auth.state.user?.roles?.[0] || 'Empleado'" class="form-control" disabled />
              </div>
              <div class="col-12">
                <label class="form-label" for="avatar">Cambiar avatar</label>
                <input id="avatar" type="file" accept="image/*" class="form-control" @change="avatar = $event.target.files[0]" />
              </div>
            </div>
            <button type="submit" class="btn btn-primary mt-4">Guardar cambios</button>
          </form>
        </div>
      </div>

      <div class="card shadow-sm">
        <div class="card-body">
          <h5 class="card-title mb-3">Cambiar contraseña</h5>
          <div v-if="mensajeClave" class="alert alert-success">{{ mensajeClave }}</div>
          <div v-if="errorClave" class="alert alert-danger">{{ errorClave }}</div>
          <form @submit.prevent="guardarClave">
            <div class="row g-3">
              <div class="col-md-6">
                <label class="form-label" for="claveActual">Contraseña actual</label>
                <input id="claveActual" v-model="clave.currentPassword" type="password" class="form-control" required />
              </div>
              <div class="col-md-6">
                <label class="form-label" for="claveNueva">Nueva contraseña</label>
                <input id="claveNueva" v-model="clave.newPassword" type="password" class="form-control" minlength="6" required />
              </div>
            </div>
            <button type="submit" class="btn btn-primary mt-4">Actualizar contraseña</button>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>
