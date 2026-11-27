<script setup>
import { auth } from '../stores/auth'
</script>

<template>
  <div class="container-fluid mt-3 py-2">
    <div class="fondo-index mx-auto">
      <div class="contenido-index">
        <h1 class="display-4 fw-bold mb-3">Bienvenido a <span class="text-warning">Qpique</span></h1>
        <p class="lead fs-4">Hola, <span class="text-info">{{ auth.state.user?.nombre || 'visitante' }}</span> 👋</p>
        <p class="fs-5">Tu sitio confiable para comprar productos de calidad. ¡Explorá nuestro catálogo y disfrutá de la mejor experiencia!</p>
        <RouterLink to="/productos" class="btn btn-lg btn-warning mt-4 shadow">
          Ver Productos <i class="bi bi-cart"></i>
        </RouterLink>
      </div>
    </div>
  </div>

  <div class="container-fluid mt-5 py-4">
    <div id="carouselQpique" class="carousel slide shadow rounded" data-bs-ride="carousel">
      <div class="carousel-inner rounded">
        <div class="carousel-item active"><img src="/img/Carrousel1.jpg" class="d-block w-100" alt="Pesca 1" /></div>
        <div class="carousel-item"><img src="/img/Carrousel2.jpg" class="d-block w-100" alt="Pesca 2" /></div>
        <div class="carousel-item"><img src="/img/Carrousel3.jpg" class="d-block w-100" alt="Pesca 3" /></div>
      </div>
      <button class="carousel-control-prev" type="button" data-bs-target="#carouselQpique" data-bs-slide="prev">
        <span class="carousel-control-prev-icon bg-dark rounded-circle p-2" aria-hidden="true"></span>
        <span class="visually-hidden">Anterior</span>
      </button>
      <button class="carousel-control-next" type="button" data-bs-target="#carouselQpique" data-bs-slide="next">
        <span class="carousel-control-next-icon bg-dark rounded-circle p-2" aria-hidden="true"></span>
        <span class="visually-hidden">Siguiente</span>
      </button>
    </div>
  </div>
</template>
