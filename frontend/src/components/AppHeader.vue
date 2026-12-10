<script setup>
import { useRouter } from 'vue-router'
import { auth } from '../stores/auth'
import { assetUrl } from '../api/http'

defineEmits(['toggle-sidebar'])

const router = useRouter()

function logout() {
  auth.logout()
  router.push('/')
}
</script>

<template>
  <header class="app-header">
    <div class="container-fluid app-header__inner">
      <button v-if="auth.state.token" type="button" class="icon-btn d-lg-none" aria-label="Abrir menú de gestión"
        @click="$emit('toggle-sidebar')">
        <i class="bi bi-list" aria-hidden="true"></i>
      </button>

      <RouterLink class="brand" to="/" aria-label="Qpique - Inicio">
        <img src="/img/Qpiquelogo1.jpg" alt="" class="brand__logo" />
        <span>
          <span class="brand__name">Qpique</span>
          <span class="brand__tagline">Casa de pesca</span>
        </span>
      </RouterLink>

      <div id="publicNav" class="collapse d-lg-flex flex-grow-1">
        <ul class="navbar-nav app-nav flex-lg-row ms-lg-4 me-auto">
          <li class="nav-item"><RouterLink class="nav-link" to="/">Inicio</RouterLink></li>
          <li class="nav-item"><RouterLink class="nav-link" to="/productos">Productos</RouterLink></li>
          <li v-if="auth.isCliente.value" class="nav-item">
            <RouterLink class="nav-link" to="/mis-compras">Mis compras</RouterLink>
          </li>
          <li class="nav-item"><RouterLink class="nav-link" to="/nosotros">Nosotros</RouterLink></li>
          <li class="nav-item"><RouterLink class="nav-link" to="/contacto">Contacto</RouterLink></li>
        </ul>

        <ul class="navbar-nav app-nav flex-lg-row align-items-lg-center gap-lg-2">
          <template v-if="auth.state.token && auth.state.user">
            <li class="nav-item dropdown">
              <a class="nav-link header-account dropdown-toggle" href="#" role="button" data-bs-toggle="dropdown"
                aria-expanded="false" aria-label="Menú de cuenta">
                <img :src="assetUrl(auth.state.user.avatar)" alt="" class="header-account__avatar" />
                <span class="header-account__name">{{ auth.state.user.nombre }}</span>
              </a>
              <ul class="dropdown-menu dropdown-menu-end">
                <li class="px-3 py-2 border-bottom mb-2">
                  <div class="fw-semibold small">{{ auth.state.user.nombre }} {{ auth.state.user.apellido }}</div>
                  <div class="text-muted small">{{ auth.state.user.roles?.[0] || 'Empleado' }}</div>
                </li>
                <li>
                  <RouterLink class="dropdown-item" to="/perfil"><i class="bi bi-person me-2"></i>Mi perfil</RouterLink>
                </li>
                <li v-if="auth.isCliente.value">
                  <RouterLink class="dropdown-item" to="/mis-compras"><i class="bi bi-bag-check me-2"></i>Mis compras</RouterLink>
                </li>
                <li>
                  <button type="button" class="dropdown-item" @click="logout">
                    <i class="bi bi-box-arrow-right me-2"></i>Cerrar sesión
                  </button>
                </li>
              </ul>
            </li>
          </template>
          <template v-else>
            <li class="nav-item"><RouterLink class="nav-link" to="/login">Ingresar</RouterLink></li>
            <li class="nav-item mt-2 mt-lg-0">
              <RouterLink class="btn btn-primary btn-sm" to="/registro">Crear cuenta</RouterLink>
            </li>
          </template>
        </ul>
      </div>

      <button type="button" class="icon-btn d-lg-none" data-bs-toggle="collapse" data-bs-target="#publicNav"
        aria-controls="publicNav" aria-expanded="false" aria-label="Mostrar navegación">
        <i class="bi bi-three-dots" aria-hidden="true"></i>
      </button>
    </div>
  </header>
</template>
