<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api, errorMessage } from '../api/http'
import PageHeader from '../components/PageHeader.vue'

const router = useRouter()

const resumen = ref({ totalHoy: 0, totalSemana: 0, totalMes: 0 })
const gananciasDiarias = ref([])
const fechaDesde = ref('')
const fechaHasta = ref('')
const cargando = ref(false)
const cargandoGrafico = ref(false)
const error = ref('')

const formatoMoneda = new Intl.NumberFormat('es-AR', {
  style: 'currency', currency: 'ARS', minimumFractionDigits: 2
})

function formatearMoneda(valor) { return formatoMoneda.format(Number(valor) || 0) }

function fechaLocal(fecha) {
  const anio = fecha.getFullYear()
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')
  return `${anio}-${mes}-${dia}`
}

function claveFecha(valor) {
  if (typeof valor === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(valor)) return valor
  // Las fechas llegan en UTC (terminan en Z); agrupamos por día local para que
  // coincida con los filtros y con la hora mostrada en el listado de ventas.
  return fechaLocal(new Date(valor))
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

const maxTotal = computed(() => Math.max(1, ...gananciasDiarias.value.map(dia => dia.total)))
const totalRango = computed(() => gananciasDiarias.value.reduce((suma, dia) => suma + dia.total, 0))
const diasConVentas = computed(() => gananciasDiarias.value.filter(dia => dia.total > 0).length)

function porcentaje(total) { return `${Math.max(0, (total / maxTotal.value) * 100)}%` }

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
      params: { fechaDesde: fechaDesde.value, fechaHasta: fechaHasta.value, pageSize: 1000 }
    })
    const agrupado = {}
    for (const venta of data.ventas || []) {
      const clave = claveFecha(venta.fecha)
      agrupado[clave] = (agrupado[clave] || 0) + (Number(venta.total) || 0)
    }
    gananciasDiarias.value = obtenerFechas(fechaDesde.value, fechaHasta.value).map(fecha => ({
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
  <div class="stack-lg">
    <PageHeader eyebrow="Reportes" title="Reporte de ganancias" icon="bi bi-graph-up-arrow"
      subtitle="Visualizá el rendimiento de las ventas por día, semana y mes.">
      <template #actions>
        <button type="button" class="btn btn-outline-secondary" @click="cargarGanancias">
          <i class="bi bi-arrow-clockwise me-1"></i> Actualizar
        </button>
      </template>
    </PageHeader>

    <div v-if="error" class="alert alert-danger d-flex align-items-start gap-2" role="alert">
      <i class="bi bi-exclamation-circle-fill mt-1"></i><span>{{ error }}</span>
    </div>

    <section class="panel">
      <h2 class="section-title">Período a analizar</h2>
      <div class="row g-3 align-items-end">
        <div class="col-md-4 col-xl-3">
          <label class="form-label" for="fechaDesde">Desde</label>
          <input id="fechaDesde" v-model="fechaDesde" type="date" class="form-control" />
        </div>
        <div class="col-md-4 col-xl-3">
          <label class="form-label" for="fechaHasta">Hasta</label>
          <input id="fechaHasta" v-model="fechaHasta" type="date" class="form-control" />
        </div>
        <div class="col-md-4 col-xl-3">
          <button type="button" class="btn btn-primary w-100" :disabled="cargandoGrafico" @click="cargarGanancias">
            <span v-if="cargandoGrafico" class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
            Buscar
          </button>
        </div>
      </div>
    </section>

    <div v-if="cargando" class="panel text-center py-5" role="status">
      <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
      <p class="text-muted mt-3 mb-0">Cargando resumen de ganancias...</p>
    </div>

    <template v-else>
      <section class="row g-3" aria-label="Resumen de ganancias">
        <div class="col-md-4">
          <article class="card stat-card">
            <span class="stat-card__icon"><i class="bi bi-calendar-day"></i></span>
            <div class="stat-card__label">Ganancia del día</div>
            <div class="stat-card__value">{{ formatearMoneda(resumen.totalHoy) }}</div>
          </article>
        </div>
        <div class="col-md-4">
          <article class="card stat-card">
            <span class="stat-card__icon"><i class="bi bi-calendar-week"></i></span>
            <div class="stat-card__label">Ganancia de la semana</div>
            <div class="stat-card__value">{{ formatearMoneda(resumen.totalSemana) }}</div>
            <button type="button" class="btn btn-sm btn-outline-primary mt-3" @click="verVentas('semana')">
              Ver ventas <i class="bi bi-arrow-right ms-1"></i>
            </button>
          </article>
        </div>
        <div class="col-md-4">
          <article class="card stat-card">
            <span class="stat-card__icon"><i class="bi bi-calendar-month"></i></span>
            <div class="stat-card__label">Ganancia del mes</div>
            <div class="stat-card__value">{{ formatearMoneda(resumen.totalMes) }}</div>
            <button type="button" class="btn btn-sm btn-outline-primary mt-3" @click="verVentas('mes')">
              Ver ventas <i class="bi bi-arrow-right ms-1"></i>
            </button>
          </article>
        </div>
      </section>

      <section class="panel">
        <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
          <h2 class="section-title mb-0">Ganancias diarias del rango</h2>
          <span class="badge-soft">{{ diasConVentas }} día(s) con ventas</span>
        </div>

        <div v-if="cargandoGrafico" class="text-center py-5" role="status">
          <div class="spinner-border text-primary" role="status"><span class="visually-hidden">Cargando...</span></div>
          <p class="text-muted mt-3 mb-0">Cargando ganancias diarias...</p>
        </div>

        <div v-else-if="!gananciasDiarias.length" class="empty-state">
          <span class="empty-state__icon"><i class="bi bi-bar-chart"></i></span>
          <h3>Sin datos para el rango</h3>
          <p>Probá con otro período.</p>
        </div>

        <template v-else>
          <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
            <p class="text-muted small mb-0">
              Total del rango: <strong class="amount">{{ formatearMoneda(totalRango) }}</strong>
            </p>
            <small class="text-muted">{{ gananciasDiarias.length }} día(s) entre {{ fechaDesde }} y {{ fechaHasta }}</small>
          </div>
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
        </template>
      </section>
    </template>
  </div>
</template>

<style scoped>
.ganancia-barras {
  max-height: 26rem;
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
  color: var(--qp-muted);
  text-align: right;
}

.ganancia-barra-pista {
  flex: 1 1 auto;
  height: 1.1rem;
  background: var(--qp-brand-soft);
  border-radius: 0.35rem;
  overflow: hidden;
}

.ganancia-barra {
  height: 100%;
  min-width: 0;
  background: linear-gradient(90deg, var(--qp-brand), #3b82f6);
  border-radius: 0.35rem;
  transition: width 0.3s ease;
}

.ganancia-barra-valor {
  flex: 0 0 7.5rem;
  font-size: 0.85rem;
  font-weight: 600;
  color: var(--qp-navy);
  text-align: right;
  white-space: nowrap;
}

@media (max-width: 576px) {
  .ganancia-barra-valor { flex-basis: 6rem; font-size: 0.75rem; }
}
</style>
