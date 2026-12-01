<script setup>
defineProps({
  title: { type: String, required: true },
  subtitle: { type: String, default: '' },
  eyebrow: { type: String, default: '' },
  icon: { type: String, default: '' }
})
</script>

<template>
  <div class="page-header">
    <div class="page-header__group">
      <span v-if="icon" class="page-header__icon"><i class="bi" :class="icon" aria-hidden="true"></i></span>
      <div>
        <span v-if="eyebrow" class="eyebrow">{{ eyebrow }}</span>
        <h1 class="page-title">{{ title }}</h1>
        <p v-if="subtitle" class="page-subtitle">{{ subtitle }}</p>
      </div>
    </div>
    <div v-if="$slots.actions" class="d-flex flex-wrap gap-2 align-items-center">
      <slot name="actions" />
    </div>
  </div>
</template>
