<script setup>
import { auth } from '../stores/auth'
import { assetUrl } from '../api/http'
</script>

<template>
  <aside id="panelControl"
    class="d-none d-md-block border rounded shadow-sm p-3 position-sticky sidebar-nav"
    style="top: 100px; height: calc(100vh - 120px); overflow-y: auto; min-width: 260px;">
    <div class="text-center mb-4">
      <img :src="assetUrl(auth.state.user?.avatar)" class="rounded-circle mb-2 shadow-sm" width="80" height="80"
        alt="Avatar" style="object-fit: cover;" />
      <h5 class="mb-0">{{ auth.state.user?.nombre }} {{ auth.state.user?.apellido }}</h5>
      <small class="text-muted fst-italic">{{ auth.state.user?.roles?.[0] || 'Empleado' }}</small>
    </div>
    <nav class="nav flex-column">
      <RouterLink class="nav-link" to="/productos"><i class="bi bi-box-seam me-2"></i>Productos</RouterLink>
      <RouterLink class="nav-link" to="/ventas"><i class="bi bi-cart-check me-2"></i>Ventas</RouterLink>
      <RouterLink class="nav-link" to="/clientes"><i class="bi bi-people-fill me-2"></i>Clientes</RouterLink>
      <RouterLink v-if="auth.hasRole('Administrador')" class="nav-link" to="/roles">
        <i class="bi bi-shield-lock me-2"></i>Usuarios y Roles
      </RouterLink>
      <RouterLink v-if="auth.hasRole('Administrador')" class="nav-link" to="/categorias">
        <i class="bi bi-tags me-2"></i>Categorías
      </RouterLink>
      <RouterLink v-if="auth.hasRole('Administrador')" class="nav-link" to="/ventas/ganancias">
        <i class="bi bi-graph-up-arrow me-2"></i>Ganancias Ventas
      </RouterLink>
    </nav>
  </aside>
</template>
