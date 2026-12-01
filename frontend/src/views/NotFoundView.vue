<script setup>
import EmptyState from '../components/EmptyState.vue'
</script>

<template>
  <div class="panel">
    <EmptyState icon="bi-signpost-split" title="Página no encontrada"
      text="La dirección que buscás no existe o fue movida.">
      <RouterLink to="/" class="btn btn-primary">
        <i class="bi bi-house me-1"></i> Volver al inicio
      </RouterLink>
    </EmptyState>
  </div>
</template>
