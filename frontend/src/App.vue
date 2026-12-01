<script setup>
import { ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { auth } from './stores/auth'
import AppHeader from './components/AppHeader.vue'
import AppSidebar from './components/AppSidebar.vue'
import AppFooter from './components/AppFooter.vue'
import AppToaster from './components/AppToaster.vue'

const route = useRoute()
const sidebarOpen = ref(false)

watch(() => route.fullPath, () => { sidebarOpen.value = false })
</script>

<template>
  <a class="skip-link" href="#contenido-principal">Ir al contenido principal</a>

  <AppHeader @toggle-sidebar="sidebarOpen = !sidebarOpen" />

  <div class="app-shell">
    <AppSidebar v-if="auth.state.token" :open="sidebarOpen" @close="sidebarOpen = false" />
    <main id="contenido-principal" role="main" class="app-main" tabindex="-1">
      <RouterView />
    </main>
  </div>

  <AppFooter />
  <AppToaster />
</template>
