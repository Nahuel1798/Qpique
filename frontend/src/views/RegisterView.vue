<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { auth } from '../stores/auth'

const router = useRouter()
const form = ref({ nombre: '', apellido: '', email: '', password: '', confirmPassword: '' })
const error = ref('')
const loading = ref(false)
const showPassword = ref(false)

async function submit() {
  error.value = ''
  if (form.value.password !== form.value.confirmPassword) {
    error.value = 'La contraseña y la confirmación no coinciden.'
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
  <div class="auth-layout">
    <aside class="auth-aside" aria-hidden="true">
      <div class="auth-aside__brand"><i class="bi bi-water fs-4"></i> Qpique</div>
      <h2>Sumate a la comunidad Qpique.</h2>
      <p>Creá tu cuenta para comprar online, armar tu carrito y consultar el historial de tus compras cuando quieras.</p>
    </aside>

    <section class="auth-form">
      <div class="auth-form__inner">
        <span class="eyebrow">Comenzá acá</span>
        <h1>Crear cuenta</h1>
        <p class="text-muted mb-4">Completá tus datos para registrarte y empezar a comprar online.</p>

        <div v-if="error" class="alert alert-danger d-flex align-items-start gap-2" role="alert">
          <i class="bi bi-exclamation-circle-fill mt-1"></i>
          <span>{{ error }}</span>
        </div>

        <form novalidate @submit.prevent="submit">
          <div class="row g-3">
            <div class="col-md-6">
              <label class="form-label" for="nombre">Nombre</label>
              <input id="nombre" v-model="form.nombre" type="text" class="form-control" placeholder="Tu nombre"
                required maxlength="20" />
            </div>
            <div class="col-md-6">
              <label class="form-label" for="apellido">Apellido</label>
              <input id="apellido" v-model="form.apellido" type="text" class="form-control" placeholder="Tu apellido"
                required maxlength="20" />
            </div>
            <div class="col-12">
              <label class="form-label" for="email">Correo electrónico</label>
              <input id="email" v-model="form.email" type="email" class="form-control" autocomplete="username"
                placeholder="nombre@ejemplo.com" required />
            </div>
            <div class="col-md-6">
              <label class="form-label" for="password">Contraseña</label>
              <div class="input-group">
                <input id="password" v-model="form.password" :type="showPassword ? 'text' : 'password'"
                  class="form-control" autocomplete="new-password" placeholder="Mínimo 8 caracteres" minlength="8" required />
                <button class="btn btn-outline-secondary" type="button"
                  :aria-label="showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'"
                  @click="showPassword = !showPassword">
                  <i class="bi" :class="showPassword ? 'bi-eye-slash' : 'bi-eye'"></i>
                </button>
              </div>
            </div>
            <div class="col-md-6">
              <label class="form-label" for="confirmPassword">Confirmar contraseña</label>
              <input id="confirmPassword" v-model="form.confirmPassword" :type="showPassword ? 'text' : 'password'"
                class="form-control" autocomplete="new-password" placeholder="Repetí la contraseña" required />
            </div>
          </div>

          <button class="btn btn-primary btn-lg w-100 mt-4" :disabled="loading" type="submit">
            <span v-if="loading" class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>
            Crear cuenta
          </button>

          <p class="text-center text-muted small mt-4 mb-0">
            ¿Ya tenés cuenta?
            <RouterLink to="/login" class="fw-semibold text-decoration-none">Ingresá acá</RouterLink>
          </p>
        </form>
      </div>
    </section>
  </div>
</template>
