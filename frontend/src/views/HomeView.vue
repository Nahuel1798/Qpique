<script setup>
import { auth } from '../stores/auth'
</script>

<template>
  <div class="stack-lg">
    <section class="hero">
      <div class="hero__content">
        <span class="hero__badge"><i class="bi bi-water"></i> Todo para la pesca</span>
        <h1>Tu próxima gran salida<br />empieza en <span class="text-warning">Qpique</span></h1>
        <p>
          Cañas, reels, señuelos e indumentaria seleccionados por expertos.
          Calidad, asesoramiento y todo en un mismo lugar.
        </p>
        <p class="small mb-0 text-white-50" v-if="auth.state.user?.nombre">
          Hola, {{ auth.state.user.nombre }}. ¡Qué bueno verte de nuevo!
        </p>
        <div class="d-flex flex-wrap gap-2 mt-4">
          <RouterLink to="/productos" class="btn btn-light btn-lg fw-semibold">
            Explorar catálogo <i class="bi bi-arrow-right ms-1"></i>
          </RouterLink>
          <RouterLink v-if="!auth.state.token" to="/registro" class="btn btn-outline-light btn-lg">
            Crear cuenta
          </RouterLink>
        </div>
      </div>
    </section>

    <section aria-labelledby="ventajas-title">
      <h2 id="ventajas-title" class="section-title">Por qué elegir Qpique</h2>
      <div class="row g-3">
        <div class="col-md-4">
          <article class="card feature-card card-hover">
            <span class="feature-card__icon"><i class="bi bi-patch-check"></i></span>
            <h3>Productos seleccionados</h3>
            <p>Marcas reconocidas y equipos probados para cada tipo de pesca.</p>
          </article>
        </div>
        <div class="col-md-4">
          <article class="card feature-card card-hover">
            <span class="feature-card__icon"><i class="bi bi-headset"></i></span>
            <h3>Asesoramiento real</h3>
            <p>Te ayudamos a elegir el equipo adecuado para tu próxima aventura.</p>
          </article>
        </div>
        <div class="col-md-4">
          <article class="card feature-card card-hover">
            <span class="feature-card__icon"><i class="bi bi-truck"></i></span>
            <h3>Compra simple</h3>
            <p>Catálogo claro, disponibilidad en tiempo real y atención cercana.</p>
          </article>
        </div>
      </div>
    </section>

    <section aria-label="Galería">
      <div id="carouselQpique" class="carousel slide carousel-shell" data-bs-ride="carousel" data-bs-interval="5000">
        <div class="carousel-indicators">
          <button type="button" data-bs-target="#carouselQpique" data-bs-slide-to="0" class="active"
            aria-current="true" aria-label="Imagen 1"></button>
          <button type="button" data-bs-target="#carouselQpique" data-bs-slide-to="1" aria-label="Imagen 2"></button>
          <button type="button" data-bs-target="#carouselQpique" data-bs-slide-to="2" aria-label="Imagen 3"></button>
        </div>
        <div class="carousel-inner">
          <div class="carousel-item active"><img src="/img/Carrousel1.jpg" class="d-block w-100" alt="Equipos de pesca" /></div>
          <div class="carousel-item"><img src="/img/Carrousel2.jpg" class="d-block w-100" alt="Jornada de pesca" /></div>
          <div class="carousel-item"><img src="/img/Carrousel3.jpg" class="d-block w-100" alt="Productos Qpique" /></div>
        </div>
        <button class="carousel-control-prev" type="button" data-bs-target="#carouselQpique" data-bs-slide="prev">
          <span class="carousel-control-prev-icon" aria-hidden="true"></span>
          <span class="visually-hidden">Anterior</span>
        </button>
        <button class="carousel-control-next" type="button" data-bs-target="#carouselQpique" data-bs-slide="next">
          <span class="carousel-control-next-icon" aria-hidden="true"></span>
          <span class="visually-hidden">Siguiente</span>
        </button>
      </div>
    </section>
  </div>
</template>
