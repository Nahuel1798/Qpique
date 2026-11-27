<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { auth } from '../stores/auth'

const router = useRouter()
const form = ref({ nombre: '', apellido: '', email: '', password: '', confirmPassword: '' })
const error = ref('')
const loading = ref(false)

async function submit() {
  error.value = ''
  if (form.value.password !== form.value.confirmPassword) {
    error.value = 'La contraseña y la confirmación de contraseña no coinciden.'
    return
  }
  loading.value = true
  try {
    await auth.register({
      nombre: form.value.nombre,
      apellido: form.value.apellido,
      email: form.value.email,
      password: form.value.password
    })
    router.push('/')
  } catch (err) {
    error.value = auth.errorMessage(err)
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="container min-vh-100 d-flex align-items-center justify-content-center py-5">
    <div class="row w-100 justify-content-center">
      <div class="col-lg-5 col-md-7">
        <div class="contenido-glassLogin p-4 rounded shadow">
          <h1 class="mb-4 text-center text-white">Registrar</h1>

          <div v-if="error" class="alert alert-danger" role="alert">{{ error }}</div>

          <form novalidate @submit.prevent="submit">
            <h5 class="mb-3 text-center text-secondary fw-light">Crear una nueva cuenta</h5>
            <hr />

            <div class="form-floating mb-3">
              <input id="nombre" v-model="form.nombre" type="text" class="form-control" placeholder="Nombre" required />
              <label for="nombre">Nombre</label>
            </div>
            <div class="form-floating mb-3">
              <input id="apellido" v-model="form.apellido" type="text" class="form-control" placeholder="Apellido" required />
              <label for="apellido">Apellido</label>
            </div>
            <div class="form-floating mb-3">
              <input id="email" v-model="form.email" type="email" class="form-control" autocomplete="username"
                placeholder="nombre@ejemplo.com" required />
              <label for="email">Correo electrónico</label>
            </div>
            <div class="form-floating mb-3">
              <input id="password" v-model="form.password" type="password" class="form-control" autocomplete="new-password"
                placeholder="Contraseña" minlength="6" required />
              <label for="password">Contraseña</label>
            </div>
            <div class="form-floating mb-4">
              <input id="confirmPassword" v-model="form.confirmPassword" type="password" class="form-control"
                autocomplete="new-password" placeholder="Confirmar contraseña" required />
              <label for="confirmPassword">Confirmar contraseña</label>
            </div>

            <button class="btn btn-primary btn-lg w-100" :disabled="loading" type="submit">
              <span v-if="loading" class="spinner-border spinner-border-sm me-2" role="status"></span>
              Registrar
            </button>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>
