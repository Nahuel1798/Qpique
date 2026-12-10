<script setup>
import { ref, useId } from 'vue'
import { assetUrl } from '../api/http'

const modal = ref(null)
const producto = ref(null)
const tituloId = `producto-imagen-${useId()}`
let instancia = null

function money(valor) { return Number(valor || 0).toFixed(2) }

function abrir(nuevoProducto) {
  producto.value = nuevoProducto
  if (!instancia && modal.value) instancia = new window.bootstrap.Modal(modal.value)
  instancia?.show()
}

defineExpose({ abrir })
</script>

<template>
  <div ref="modal" class="modal fade" tabindex="-1" :aria-labelledby="tituloId" aria-hidden="true">
    <div class="modal-dialog modal-lg modal-dialog-centered modal-dialog-scrollable">
      <div class="modal-content">
        <div class="modal-header">
          <h5 :id="tituloId" class="modal-title">{{ producto?.nombre }}</h5>
          <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
        </div>
        <div v-if="producto" class="modal-body">
          <img :src="assetUrl(producto.imagenUrl || '/img/sinimagen.jpg')" :alt="producto.nombre"
            class="product-image-large mb-3" />
          <div class="d-flex flex-wrap justify-content-between align-items-center gap-3 mb-3">
            <span class="amount fs-4">${{ money(producto.precio) }}</span>
            <span class="badge-soft badge-soft--muted">
              {{ producto.stock > 0 ? `${producto.stock} unidades disponibles` : 'Sin stock' }}
            </span>
          </div>
          <h6 class="mb-1">Descripción</h6>
          <p class="text-muted mb-0">{{ producto.descripcion || 'Sin descripción' }}</p>
        </div>
      </div>
    </div>
  </div>
</template>
