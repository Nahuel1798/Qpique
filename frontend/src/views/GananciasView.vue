<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api, assetUrl, errorMessage } from '../api/http'

const router = useRouter()

const resumen = ref({ totalHoy: 0, totalSemana: 0, totalMes: 0 })
const gananciasDiarias = ref([])
const fechaDesde = ref('')
const fechaHasta = ref('')
const cargando = ref(false)
const cargandoGrafico = ref(false)
const error = ref('')

const formatoMoneda = new Intl.NumberFormat('es-AR', {
  style: 'currency',
  currency: 'ARS',
  minimumFractionDigits: 2
})

function formatearMoneda(valor) {
  return formatoMoneda.format(Number(valor) || 0)
}

function fechaLocal(fecha) {
  const anio = fecha.getFullYear()
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')
  return `${anio}-${mes}-${dia}`
}

function claveFecha(valor) {
  if (typeof valor === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(valor)) return valor
  const fecha = new Date(valor)
  if (typeof valor === 'string' && /z$/i.test(valor.trim())) {
    return `${fecha.getUTCFullYear()}-${String(fecha.getUTCMonth() + 1).padStart(2, '0')}-${String(fecha.getUTCDate()).padStart(2, '0')}`
  }
  return fechaLocal(fecha)
}

function obtenerFechas(desde, hasta) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(desde) || !/^\d{4}-\d{2}-\d{2}$/.test(hasta)) return []
  const actual = new Date(`${desde}T00:00:00`)
  const fin = new Date(`${hasta}T00:00:00`)
  const fechas = []
  while (actual <= fin && fechas.length < 366) {
    fechas.push(fechaLocal(actual))
    actual.setDate(actual.getDate() + 1)
  }
  return fechas
}

function etiquetaFecha(fecha) {
  return new Intl.DateTimeFormat('es-AR', { day: '2-digit', month: '2-digit' })
    .format(new Date(`${fecha}T00:00:00`))
}

const maxTotal = computed(() => Math.max(1, ...gananciasDiarias.value.map((dia) => dia.total)))
const totalRango = computed(() => gananciasDiarias.value.reduce((suma, dia) => suma + dia.total, 0))
const diasConVentas = computed(() => gananciasDiarias.value.filter((dia) => dia.total > 0).length)

function porcentaje(total) {
  return `${Math.max(0, (total / maxTotal.value) * 100)}%`
}

async function cargarResumen() {
  cargando.value = true
  try {
    const { data } = await api.get('/api/VentasApi/Resumen')
    resumen.value = {
      totalHoy: Number(data.totalHoy) || 0,
      totalSemana: Number(data.totalSemana) || 0,
      totalMes: Number(data.totalMes) || 0
    }
  } catch (err) {
    error.value = 'Error al cargar el resumen de ganancias: ' + errorMessage(err)
  } finally {
    cargando.value = false
  }
}

async function cargarGrafico() {
  if (!fechaDesde.value || !fechaHasta.value) {
    error.value = 'Seleccioná las fechas desde y hasta para buscar.'
    return
  }
  if (fechaDesde.value > fechaHasta.value) {
    error.value = 'La fecha desde no puede ser mayor a la fecha hasta.'
    return
  }

  cargandoGrafico.value = true
  try {
    const { data } = await api.get('/api/VentasApi/Filtradas', {
      params: {
        fechaDesde: fechaDesde.value,
        fechaHasta: fechaHasta.value,
        pageSize: 1000
      }
    })
    const agrupado = {}
    for (const venta of data.ventas || []) {
      const clave = claveFecha(venta.fecha)
      agrupado[clave] = (agrupado[clave] || 0) + (Number(venta.total) || 0)
    }
    gananciasDiarias.value = obtenerFechas(fechaDesde.value, fechaHasta.value).map((fecha) => ({
      fecha,
      total: agrupado[fecha] || 0
    }))
  } catch (err) {
    error.value = 'Error al cargar ganancias: ' + errorMessage(err)
  } finally {
    cargandoGrafico.value = false
  }
}

async function cargarGanancias() {
  error.value = ''
  await cargarResumen()
  await cargarGrafico()
}

function verVentas(rango) {
  router.push({ path: '/ventas', query: { fecha: fechaDesde.value, rango } })
}

onMounted(() => {
  const ahora = new Date()
  fechaDesde.value = fechaLocal(new Date(ahora.getFullYear(), ahora.getMonth(), 1))
  fechaHasta.value = fechaLocal(new Date(ahora.getFullYear(), ahora.getMonth() + 1, 0))
  cargarGanancias()
})
</script>

<template>
  <div class="container-fluid py-4">
    <div class="contenido-glass">
      <h2 class="mb-4"><i class="bi bi-graph-up-arrow me-2"></i> Reporte de Ganancias</h2>

      <div v-if="error" class="alert alert-danger" role="alert">
        {{ error }}
      </div>

      <!-- Filtro Fecha -->
      <div class="row mb-4 g-3 align-items-end">
        <div class="col-md-3">
          <label for="fechaDesde" class="form-label">Fecha Desde:</label>
          <input id="fechaDesde" v-model="fechaDesde" type="date" class="form-control" />
        </div>
        <div class="col-md-3">
          <label for="fechaHasta" class="form-label">Fecha Hasta:</label>
          <input id="fechaHasta" v-model="fechaHasta" type="date" class="form-control" />
        </div>
        <div class="col-md-3 d-flex align-items-end">
          <button class="btn btn-primary" type="button" :disabled="cargandoGrafico" @click="cargarGanancias">
            <span v-if="cargandoGrafico" class="spinner-border spinner-border-sm me-2" role="status"></span>
            Buscar
          </button>
        </div>
      </div>

      <!-- Ganancias -->
      <div v-if="cargando" class="text-center py-5" role="status">
        <div class="spinner-border text-primary" role="status"></div>
        <p class="text-muted mt-2 mb-0">Cargando resumen de ganancias...</p>
      </div>

      <div v-else class="row mb-4 g-3">
        <div class="col-md-4">
          <div class="bg-light p-3 rounded shadow-sm text-center h-100">
            <h6 class="text-muted">Ganancia del Día</h6>
            <h4>{{ formatearMoneda(resumen.totalHoy) }}</h4>
          </div>
        </div>
        <div class="col-md-4">
          <div class="bg-light p-3 rounded shadow-sm text-center h-100">
            <h6 class="text-muted">Ganancia de la Semana</h6>
            <h4>{{ formatearMoneda(resumen.totalSemana) }}</h4>
            <button class="btn btn-sm btn-outline-primary mt-2" type="button" @click="verVentas('semana')">
              Ver ventas
            </button>
          </div>
        </div>
        <div class="col-md-4">
          <div class="bg-light p-3 rounded shadow-sm text-center h-100">
            <h6 class="text-muted">Ganancia del Mes</h6>
            <h4>{{ formatearMoneda(resumen.totalMes) }}</h4>
            <button class="btn btn-sm btn-outline-primary mt-2" type="button" @click="verVentas('mes')">
              Ver ventas
            </button>
          </div>
        </div>
      </div>

      <!-- Gráfico de ganancias diarias del rango (barras con CSS, sin dependencias extra) -->
      <div class="card shadow-sm">
        <div class="card-body">
          <div class="d-flex justify-content-between align-items-center flex-wrap gap-2 mb-3">
            <h5 class="card-title mb-0">Ganancias Diarias del Rango</h5>
            <span class="badge bg-primary rounded-pill">{{ diasConVentas }} día(s) con ventas</span>
          </div>

          <div v-if="cargandoGrafico" class="text-center py-5" role="status">
            <div class="spinner-border text-primary" role="status"></div>
            <p class="text-muted mt-2 mb-0">Cargando ganancias diarias...</p>
          </div>

          <div v-else-if="!gananciasDiarias.length" class="text-center py-5 text-muted">
            <i class="bi bi-bar-chart fs-1 d-block mb-2"></i>
            <p class="mb-0">No hay datos para el rango seleccionado.</p>
          </div>

          <template v-else>
            <p class="ganancia-total-rango">
              Total del rango: <strong>{{ formatearMoneda(totalRango) }}</strong>
            </p>
            <div class="ganancia-barras">
              <div v-for="dia in gananciasDiarias" :key="dia.fecha" class="ganancia-barra-fila">
                <span class="ganancia-barra-fecha">{{ etiquetaFecha(dia.fecha) }}</span>
                <div class="ganancia-barra-pista">
                  <div class="ganancia-barra" :style="{ width: porcentaje(dia.total) }"
                    :title="`${etiquetaFecha(dia.fecha)}: ${formatearMoneda(dia.total)}`"></div>
                </div>
                <span class="ganancia-barra-valor">{{ formatearMoneda(dia.total) }}</span>
              </div>
            </div>
            <small class="text-muted d-block mt-2">
              Mostrando {{ gananciasDiarias.length }} día(s) entre {{ fechaDesde }} y {{ fechaHasta }}.
            </small>
          </template>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.ganancia-total-rango {
  font-size: 0.95rem;
  margin-bottom: 0.75rem;
}

.ganancia-barras {
  max-height: 24rem;
  overflow-y: auto;
  padding-right: 0.5rem;
}

.ganancia-barra-fila {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  margin-bottom: 0.4rem;
}

.ganancia-barra-fecha {
  flex: 0 0 4.5rem;
  font-size: 0.8rem;
  color: #6c757d;
  text-align: right;
}

.ganancia-barra-pista {
  flex: 1 1 auto;
  height: 1.1rem;
  background-color: rgba(13, 110, 253, 0.1);
  border-radius: 0.35rem;
  overflow: hidden;
}

.ganancia-barra {
  height: 100%;
  min-width: 0;
  background-color: #0d6efd;
  border-radius: 0.35rem;
  transition: width 0.3s ease;
}

.ganancia-barra-valor {
  flex: 0 0 7.5rem;
  font-size: 0.85rem;
  font-weight: 600;
  color: #123f8d;
  text-align: right;
  white-space: nowrap;
}

@media (max-width: 576px) {
  .ganancia-barra-valor {
    flex-basis: 6rem;
    font-size: 0.75rem;
  }
}
</style>
