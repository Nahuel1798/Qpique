<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { auth } from '../stores/auth'

const route = useRoute()
const router = useRouter()
const form = ref({ email: '', password: '' })
const error = ref('')
const loading = ref(false)
const showPassword = ref(false)

async function submit() {
  error.value = ''
  loading.value = true
  try {
    await auth.login({ ...form.value })
    // Solo rutas internas: evita redirecciones a dominios externos.
    const redirect = typeof route.query.redirect === 'string' && route.query.redirect.startsWith('/')
      ? route.query.redirect
      : '/'
    router.push(redirect)
  } catch (err) {
    error.value = auth.errorMessage(err)
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="auth-layout">
    <aside class="auth-aside" aria-hidden="true">
      <div class="auth-aside__brand"><i class="bi bi-water fs-4"></i> Qpique</div>
      <h2>El equipo correcto hace la diferencia.</h2>
      <p>Accedé a tu catálogo, gestioná ventas y seguí cada movimiento de tu negocio desde un solo lugar.</p>
    </aside>

    <section class="auth-form">
      <div class="auth-form__inner">
        <span class="eyebrow">Bienvenido de nuevo</span>
        <h1>Iniciar sesión</h1>
        <p class="text-muted mb-4">Ingresá con tu cuenta para continuar.</p>

        <div v-if="error" class="alert alert-danger d-flex align-items-start gap-2" role="alert">
          <i class="bi bi-exclamation-circle-fill mt-1"></i>
          <span>{{ error }}</span>
        </div>

        <form novalidate @submit.prevent="submit">
          <div class="mb-3">
            <label class="form-label" for="email">Correo electrónico</label>
            <input id="email" v-model="form.email" type="email" class="form-control" autocomplete="username"
              placeholder="nombre@ejemplo.com" required />
          </div>

          <div class="mb-3">
            <label class="form-label" for="password">Contraseña</label>
            <div class="input-group">
              <input id="password" v-model="form.password" :type="showPassword ? 'text' : 'password'" class="form-control"
                autocomplete="current-password" placeholder="Tu contraseña" required />
              <button class="btn btn-outline-secondary" type="button" :aria-label="showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'"
                @click="showPassword = !showPassword">
                <i class="bi" :class="showPassword ? 'bi-eye-slash' : 'bi-eye'"></i>
              </button>
            </div>
          </div>

          <button class="btn btn-primary btn-lg w-100 mt-2" :disabled="loading" type="submit">
            <span v-if="loading" class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>
            Ingresar
          </button>

          <p class="text-center text-muted small mt-4 mb-0">
            ¿No tenés cuenta?
            <RouterLink to="/registro" class="fw-semibold text-decoration-none">Registrate acá</RouterLink>
          </p>
        </form>
      </div>
    </section>
  </div>
</template>
