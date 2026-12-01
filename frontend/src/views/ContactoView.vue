<script setup>
import { ref } from 'vue'
import PageHeader from '../components/PageHeader.vue'

const form = ref({ nombre: '', email: '', mensaje: '' })
const enviado = ref(false)

function enviar() {
  enviado.value = true
}

function nuevoMensaje() {
  form.value = { nombre: '', email: '', mensaje: '' }
  enviado.value = false
}
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Atención al cliente" title="Contáctanos"
      subtitle="Contanos qué necesitás y te respondemos a la brevedad." icon="bi bi-envelope-paper" />

    <div class="row g-4 align-items-start">
      <div class="col-lg-8">
        <section class="panel">
          <div v-if="enviado" class="alert alert-success d-flex align-items-start gap-3" role="status">
            <i class="bi bi-check-circle-fill fs-5"></i>
            <div>
              <div class="fw-semibold">¡Mensaje enviado!</div>
              <div class="small">Gracias por escribirnos, te responderemos pronto.</div>
              <button type="button" class="btn btn-sm btn-outline-success mt-3" @click="nuevoMensaje">
                Escribir otro mensaje
              </button>
            </div>
          </div>

          <form v-else @submit.prevent="enviar">
            <div class="row g-3">
              <div class="col-md-6">
                <label class="form-label" for="nombre">Nombre</label>
                <input id="nombre" v-model="form.nombre" type="text" class="form-control" placeholder="Tu nombre"
                  required maxlength="100" />
              </div>
              <div class="col-md-6">
                <label class="form-label" for="email">Correo electrónico</label>
                <input id="email" v-model="form.email" type="email" class="form-control"
                  placeholder="nombre@ejemplo.com" required />
              </div>
              <div class="col-12">
                <label class="form-label" for="mensaje">Mensaje</label>
                <textarea id="mensaje" v-model="form.mensaje" class="form-control" rows="6"
                  placeholder="¿En qué podemos ayudarte?" required maxlength="1000"></textarea>
                <div class="form-text text-end">{{ form.mensaje.length }}/1000</div>
              </div>
            </div>
            <button type="submit" class="btn btn-primary mt-4">
              <i class="bi bi-send me-1"></i> Enviar mensaje
            </button>
          </form>
        </section>
      </div>

      <div class="col-lg-4">
        <aside class="panel h-100">
          <h2 class="section-title">Otros canales</h2>
          <div class="d-flex align-items-start gap-3 mb-4">
            <span class="feature-card__icon mb-0"><i class="bi bi-instagram"></i></span>
            <div>
              <div class="fw-semibold">Instagram</div>
              <a href="https://www.instagram.com/qpiquesanluis" target="_blank" rel="noopener">@qpiquesanluis</a>
            </div>
          </div>
          <div class="d-flex align-items-start gap-3 mb-4">
            <span class="feature-card__icon mb-0"><i class="bi bi-geo-alt"></i></span>
            <div>
              <div class="fw-semibold">Ubicación</div>
              <div class="text-muted small">San Luis, Argentina</div>
            </div>
          </div>
          <div class="d-flex align-items-start gap-3">
            <span class="feature-card__icon mb-0"><i class="bi bi-clock-history"></i></span>
            <div>
              <div class="fw-semibold">Respuestas</div>
              <div class="text-muted small">Te respondemos a la brevedad.</div>
            </div>
          </div>
        </aside>
      </div>
    </div>
  </div>
</template>
