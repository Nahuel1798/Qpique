<script setup>
import { auth } from './stores/auth'
import AppHeader from './components/AppHeader.vue'
import AppSidebar from './components/AppSidebar.vue'
import AppFooter from './components/AppFooter.vue'
</script>

<template>
  <AppHeader />

  <div class="d-flex flex-grow-1 container-fluid pt-5 mt-4 gap-4">
    <AppSidebar v-if="auth.state.token" />
    <main role="main" class="flex-grow-1 mt-1">
      <RouterView />
    </main>
  </div>

  <AppFooter />
</template>
