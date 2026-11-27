<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { auth } from '../stores/auth'

const route = useRoute()
const router = useRouter()
const form = ref({ email: '', password: '' })
const error = ref('')
const loading = ref(false)

async function submit() {
  error.value = ''
  loading.value = true
  try {
    await auth.login({ ...form.value })
    router.push(route.query.redirect || '/')
  } catch (err) {
    error.value = auth.errorMessage(err)
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="container min-vh-100 d-flex align-items-center justify-content-center">
    <div class="row w-100 justify-content-center">
      <div class="col-lg-5 col-md-7">
        <div class="contenido-glassLogin p-4 rounded shadow">
          <h1 class="mb-4 text-center text-white">Iniciar sesión</h1>

          <div v-if="error" class="alert alert-danger" role="alert">{{ error }}</div>

          <form novalidate @submit.prevent="submit">
            <h5 class="mb-3 text-center text-secondary fw-light">Usa una cuenta local para iniciar sesión</h5>
            <hr />

            <div class="form-floating mb-3">
              <input id="email" v-model="form.email" type="email" class="form-control" autocomplete="username"
                placeholder="nombre@ejemplo.com" required />
              <label for="email">Correo electrónico</label>
            </div>

            <div class="form-floating mb-3">
              <input id="password" v-model="form.password" type="password" class="form-control"
                autocomplete="current-password" placeholder="contraseña" required />
              <label for="password">Contraseña</label>
            </div>

            <button class="btn btn-primary btn-lg w-100 mb-3" :disabled="loading" type="submit">
              <span v-if="loading" class="spinner-border spinner-border-sm me-2" role="status"></span>
              Iniciar sesión
            </button>

            <div class="text-center">
              <p>
                <RouterLink to="/registro" class="link-secondary text-decoration-none">
                  <i class="bi bi-person-plus me-1"></i> Registrarse como nuevo usuario
                </RouterLink>
              </p>
            </div>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>
