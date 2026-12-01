<script setup>
import { useToasts } from '../composables/useToasts'

const { toasts, dismiss } = useToasts()

const icons = {
  success: 'bi-check-circle-fill',
  error: 'bi-exclamation-circle-fill',
  info: 'bi-info-circle-fill'
}
</script>

<template>
  <div class="toast-stack" role="region" aria-label="Notificaciones" aria-live="polite">
    <TransitionGroup name="toast">
      <div v-for="item in toasts" :key="item.id" class="qp-toast" :class="`qp-toast--${item.type}`" role="status">
        <i class="bi qp-toast__icon" :class="icons[item.type]" aria-hidden="true"></i>
        <span class="qp-toast__text">{{ item.message }}</span>
        <button type="button" class="qp-toast__close" aria-label="Cerrar notificación" @click="dismiss(item.id)">
          <i class="bi bi-x-lg"></i>
        </button>
      </div>
    </TransitionGroup>
  </div>
</template>

<style scoped>
.toast-enter-active,
.toast-leave-active {
  transition: opacity 0.2s ease, transform 0.2s ease;
}

.toast-enter-from,
.toast-leave-to {
  opacity: 0;
  transform: translateX(12px);
}
</style>
