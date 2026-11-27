<script setup>
import { useRouter } from 'vue-router'
import { auth } from '../stores/auth'
import { assetUrl } from '../api/http'

const router = useRouter()

function logout() {
  auth.logout()
  router.push('/')
}
</script>

<template>
  <header>
    <nav class="navbar navbar-expand-lg fixed-top py-3">
      <div class="container-fluid">
        <RouterLink class="navbar-brand d-flex align-items-center gap-2" to="/">
          <img src="/img/QpiqueLogo.jpeg" alt="Logo Qpique" class="rounded-circle shadow-sm"
            style="height: 40px; width: 40px; object-fit: cover;" />
          <span class="fw-bold fs-4 text-primary">Qpique</span>
        </RouterLink>

        <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#navbarNav"
          aria-controls="navbarNav" aria-expanded="false" aria-label="Toggle navigation">
          <span class="navbar-toggler-icon"></span>
        </button>

        <div class="collapse navbar-collapse justify-content-between" id="navbarNav">
          <ul class="navbar-nav me-auto">
            <li class="nav-item"><RouterLink class="nav-link fw-semibold" to="/">Inicio</RouterLink></li>
            <li class="nav-item"><RouterLink class="nav-link fw-semibold" to="/nosotros">Nosotros</RouterLink></li>
            <li class="nav-item"><RouterLink class="nav-link fw-semibold" to="/productos">Productos</RouterLink></li>
          </ul>

          <ul class="navbar-nav ms-auto">
            <template v-if="auth.state.token && auth.state.user">
              <li class="nav-item dropdown">
                <a class="nav-link dropdown-toggle d-flex align-items-center" href="#" role="button"
                  data-bs-toggle="dropdown" aria-expanded="false">
                  <img :src="assetUrl(auth.state.user.avatar)" class="rounded-circle me-2 border shadow-sm" width="36"
                    height="36" alt="Avatar" />
                  <span class="fw-semibold">{{ auth.state.user.nombre }} {{ auth.state.user.apellido }}</span>
                </a>
                <ul class="dropdown-menu dropdown-menu-end shadow-sm animate__animated animate__fadeIn">
                  <li>
                    <RouterLink class="dropdown-item" to="/perfil"><i class="bi bi-person-circle me-2"></i>Perfil</RouterLink>
                  </li>
                  <li><hr class="dropdown-divider" /></li>
                  <li>
                    <button type="button" class="dropdown-item" @click="logout">
                      <i class="bi bi-box-arrow-right me-2"></i>Cerrar sesión
                    </button>
                  </li>
                </ul>
              </li>
            </template>
            <template v-else>
              <li class="nav-item"><RouterLink class="nav-link fw-semibold" to="/login">Iniciar sesión</RouterLink></li>
              <li class="nav-item"><RouterLink class="nav-link fw-semibold" to="/registro">Registrarse</RouterLink></li>
            </template>
          </ul>
        </div>
      </div>
    </nav>
  </header>
</template>
