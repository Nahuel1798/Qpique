<script setup>
import { auth } from '../stores/auth'
import { assetUrl } from '../api/http'

defineProps({ open: { type: Boolean, default: false } })
defineEmits(['close'])
</script>

<template>
  <div class="sidebar-backdrop" :class="{ 'is-visible': open }" @click="$emit('close')" aria-hidden="true"></div>

  <aside id="panelControl" class="app-sidebar" :class="{ 'is-open': open }" aria-label="Panel de gestión">
    <div class="d-flex justify-content-between align-items-start">
      <div class="sidebar-user flex-grow-1">
        <img :src="assetUrl(auth.state.user?.avatar)" alt="" class="sidebar-user__avatar" />
        <div class="min-w-0">
          <div class="sidebar-user__name">{{ auth.state.user?.nombre }} {{ auth.state.user?.apellido }}</div>
          <span class="badge-soft mt-1">{{ auth.state.user?.roles?.[0] || 'Empleado' }}</span>
        </div>
      </div>
      <button type="button" class="icon-btn d-lg-none" aria-label="Cerrar menú" @click="$emit('close')">
        <i class="bi bi-x-lg"></i>
      </button>
    </div>

    <nav class="sidebar-nav">
      <template v-if="auth.isStaff.value">
        <p class="sidebar-label">Gestión</p>
        <RouterLink class="nav-link" to="/productos" @click="$emit('close')">
          <i class="bi bi-box-seam"></i>Productos
        </RouterLink>
        <RouterLink class="nav-link" to="/ventas" @click="$emit('close')">
          <i class="bi bi-cart-check"></i>Ventas
        </RouterLink>
        <RouterLink class="nav-link" to="/clientes" @click="$emit('close')">
          <i class="bi bi-people"></i>Clientes
        </RouterLink>
      </template>

      <template v-if="auth.hasRole('Administrador')">
        <p class="sidebar-label">Administración</p>
        <RouterLink class="nav-link" to="/categorias" @click="$emit('close')">
          <i class="bi bi-tags"></i>Categorías
        </RouterLink>
        <RouterLink class="nav-link" to="/roles" @click="$emit('close')">
          <i class="bi bi-shield-lock"></i>Usuarios y roles
        </RouterLink>
        <RouterLink class="nav-link" to="/ventas/ganancias" @click="$emit('close')">
          <i class="bi bi-graph-up-arrow"></i>Ganancias
        </RouterLink>
      </template>

      <template v-if="auth.isCliente.value">
        <p class="sidebar-label">Mi cuenta</p>
        <RouterLink class="nav-link" to="/productos" @click="$emit('close')">
          <i class="bi bi-shop"></i>Tienda
        </RouterLink>
        <RouterLink class="nav-link" to="/mis-compras" @click="$emit('close')">
          <i class="bi bi-bag-check"></i>Mis compras
        </RouterLink>
      </template>

      <div class="sidebar-footer">
        <RouterLink class="nav-link" to="/perfil" @click="$emit('close')">
          <i class="bi bi-person-circle"></i>Mi perfil
        </RouterLink>
      </div>
    </nav>
  </aside>
</template>
