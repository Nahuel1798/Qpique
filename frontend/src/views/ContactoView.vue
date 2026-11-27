<script setup>
import { ref } from 'vue'

const form = ref({ nombre: '', email: '', mensaje: '' })
const enviado = ref(false)

function enviar() {
  enviado.value = true
}
</script>

<template>
  <div class="container-fluid mt-3 mb-5" style="max-width: 600px;">
    <h2 class="mb-4 text-primary fw-bold"><i class="bi bi-envelope-fill me-2"></i>Contáctanos</h2>
    <p class="mb-4 text-muted">
      ¿Tenés alguna consulta o querés más información? Completá el formulario y te responderemos a la brevedad.
    </p>

    <div v-if="enviado" class="alert alert-success">
      Gracias por contactarnos. Te responderemos pronto.
    </div>

    <form class="was-validated" @submit.prevent="enviar">
      <div class="mb-3">
        <label for="nombre" class="form-label fw-semibold">Nombre</label>
        <input id="nombre" v-model="form.nombre" type="text" class="form-control" required maxlength="100" />
        <div class="invalid-feedback">Por favor, ingresá tu nombre.</div>
      </div>
      <div class="mb-3">
        <label for="email" class="form-label fw-semibold">Correo electrónico</label>
        <input id="email" v-model="form.email" type="email" class="form-control" required />
        <div class="invalid-feedback">Por favor, ingresá un correo válido.</div>
      </div>
      <div class="mb-3">
        <label for="mensaje" class="form-label fw-semibold">Mensaje</label>
        <textarea id="mensaje" v-model="form.mensaje" class="form-control" rows="5" required maxlength="1000"></textarea>
        <div class="invalid-feedback">Por favor, escribí tu mensaje.</div>
      </div>
      <button type="submit" class="btn btn-primary w-100">Enviar</button>
    </form>
  </div>
</template>
