<script setup>
import { computed, onMounted, ref } from 'vue'
import { api, assetUrl, errorMessage } from '../api/http'
import { auth } from '../stores/auth'
import PageHeader from '../components/PageHeader.vue'
import EmptyState from '../components/EmptyState.vue'

const compras = ref([])
const total = ref(0)
const page = ref(1)
const pageSize = ref(10)
const cargando = ref(true)
const error = ref('')

const totalPages = computed(() => Math.max(1, Math.ceil(total.value / pageSize.value)))

function money(valor) { return Number(valor || 0).toFixed(2) }

function formatFecha(fecha) {
  const f = new Date(fecha)
  if (Number.isNaN(f.getTime())) return ''
  const fechaTexto = new Intl.DateTimeFormat('es-AR', { year: 'numeric', month: '2-digit', day: '2-digit' }).format(f)
  const horaTexto = new Intl.DateTimeFormat('es-AR', { hour: '2-digit', minute: '2-digit', hour12: false }).format(f)
  return `${fechaTexto} ${horaTexto}`
}

function metodoPagoLabel(metodo) {
  const map = { Efectivo: 'Efectivo', MercadoPago: 'Mercado Pago', Tarjeta: 'Tarjeta' }
  return map[metodo] || metodo || 'Sin especificar'
}

async function cargarCompras() {
  cargando.value = true
  error.value = ''
  try {
    const { data } = await api.get('/api/VentasApi/MisCompras', { params: { page: page.value, pageSize: pageSize.value } })
    compras.value = data.ventas || []
    total.value = data.total || 0
  } catch (err) {
    error.value = errorMessage(err)
    compras.value = []
  } finally {
    cargando.value = false
  }
}

function cambiarPagina(nueva) {
  if (nueva < 1 || nueva > totalPages.value) return
  page.value = nueva
  cargarCompras()
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

onMounted(cargarCompras)
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Mi cuenta" title="Mis compras" icon="bi bi-bag-check"
      subtitle="Acá podés ver el historial de compras realizadas con tu cuenta.">
      <template #actions>
        <RouterLink to="/productos" class="btn btn-primary">
          <i class="bi bi-shop me-1"></i> Ir a la tienda
        </RouterLink>
      </template>
    </PageHeader>

    <section class="panel">
      <div class="d-flex align-items-center justify-content-between gap-3 mb-4 flex-wrap">
        <div>
          <div class="fw-semibold">{{ auth.state.user?.nombre }} {{ auth.state.user?.apellido }}</div>
          <div class="text-muted small">{{ auth.state.user?.email }}</div>
        </div>
        <span class="badge-soft">{{ total }} compra{{ total === 1 ? '' : 's' }}</span>
      </div>

      <div v-if="cargando" class="text-center py-5" role="status">
        <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
        <p class="text-muted mt-3 mb-0">Cargando tus compras...</p>
      </div>

      <div v-else-if="error" class="alert alert-danger" role="alert">
        <i class="bi bi-exclamation-circle me-2"></i>{{ error }}
      </div>

      <EmptyState v-else-if="!compras.length" icon="bi-bag" title="Todavía no hiciste compras"
        text="Cuando realices una compra, vas a poder ver el detalle acá.">
        <RouterLink to="/productos" class="btn btn-primary btn-sm">Explorar productos</RouterLink>
      </EmptyState>

      <div v-else class="d-flex flex-column gap-3">
        <article v-for="compra in compras" :key="compra.id" class="card">
          <div class="card-body">
            <div class="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-3">
              <div>
                <div class="d-flex align-items-center gap-2 flex-wrap">
                  <h3 class="h6 mb-0">Pedido #{{ compra.id }}</h3>
                  <span class="badge-soft">{{ metodoPagoLabel(compra.metodoPago) }}</span>
                </div>
                <div class="text-muted small mt-1">
                  <i class="bi bi-calendar3 me-1"></i>{{ formatFecha(compra.fecha) }}
                </div>
              </div>
              <div class="text-end">
                <div class="text-muted small">Total</div>
                <div class="amount fs-5">${{ money(compra.total) }}</div>
              </div>
            </div>

            <div class="table-responsive">
              <table class="table table-sm align-middle mb-0">
                <thead>
                  <tr>
                    <th>Producto</th>
                    <th class="text-center">Cantidad</th>
                    <th class="text-end">Precio</th>
                    <th class="text-end">Subtotal</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="(det, idx) in compra.detalles" :key="idx">
                    <td>
                      <div class="d-flex align-items-center gap-2">
                        <img :src="assetUrl(det.imagenUrl || '/img/sinimagen.jpg')" alt="" class="rounded"
                          style="width:40px;height:40px;object-fit:cover;" />
                        <span>{{ det.productoNombre }}</span>
                      </div>
                    </td>
                    <td class="text-center">{{ det.cantidad }}</td>
                    <td class="text-end">${{ money(det.precioUnitario) }}</td>
                    <td class="text-end fw-semibold">${{ money(det.precioUnitario * det.cantidad) }}</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
        </article>
      </div>

      <nav v-if="totalPages > 1" aria-label="Paginación de compras" class="mt-4 d-flex justify-content-center">
        <ul class="pagination flex-wrap">
          <li class="page-item" :class="{ disabled: page === 1 }">
            <button class="page-link" type="button" @click="cambiarPagina(page - 1)">Anterior</button>
          </li>
          <li v-for="p in totalPages" :key="p" class="page-item" :class="{ active: p === page }">
            <button class="page-link" type="button" @click="cambiarPagina(p)">{{ p }}</button>
          </li>
          <li class="page-item" :class="{ disabled: page === totalPages }">
            <button class="page-link" type="button" @click="cambiarPagina(page + 1)">Siguiente</button>
          </li>
        </ul>
      </nav>
    </section>
  </div>
</template>
