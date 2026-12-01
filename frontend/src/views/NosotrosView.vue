<script setup>
import PageHeader from '../components/PageHeader.vue'
</script>

<template>
  <div class="stack-lg">
    <PageHeader eyebrow="Nuestra historia" title="Sobre Qpique"
      subtitle="Apasionados por la pesca, comprometidos con quienes salen a buscarla." icon="bi bi-compass" />

    <section class="panel">
      <div class="row align-items-center g-4">
        <div class="col-lg-6">
          <img src="/img/FotoIndex.jpeg" alt="Tienda Qpique" class="img-fluid w-100 rounded-4 shadow-sm" />
        </div>
        <div class="col-lg-6">
          <h2 class="h4 mb-3">Más que una tienda, un lugar para los que aman el río</h2>
          <p class="text-muted">
            En <strong>Qpique</strong> somos apasionados por la pesca deportiva. Desde nuestros inicios nos dedicamos a
            brindar los mejores productos, asesoramiento personalizado y un servicio cálido para todos los amantes
            del río, el mar y la aventura.
          </p>
          <p class="text-muted">
            Contamos con una amplia variedad de artículos: cañas, reels, boyas, anzuelos, indumentaria y mucho más.
            Trabajamos con marcas reconocidas y productos seleccionados por expertos.
          </p>
          <p class="text-muted mb-0">
            Seguimos creciendo, siempre cerca de nuestros clientes y atentos a sus necesidades. En Qpique no vendemos
            solo artículos: ¡vendemos experiencias!
          </p>
          <RouterLink to="/productos" class="btn btn-primary mt-4">
            <i class="bi bi-box-seam me-1"></i> Ver productos
          </RouterLink>
        </div>
      </div>
    </section>

    <section class="row g-3" aria-label="Lo que nos define">
      <div class="col-md-4">
        <article class="card feature-card card-hover">
          <span class="feature-card__icon"><i class="bi bi-award"></i></span>
          <h3>Calidad comprobada</h3>
          <p>Cada producto es elegido por personas que conocen el agua.</p>
        </article>
      </div>
      <div class="col-md-4">
        <article class="card feature-card card-hover">
          <span class="feature-card__icon"><i class="bi bi-people"></i></span>
          <h3>Atención cercana</h3>
          <p>Te acompañamos antes, durante y después de tu compra.</p>
        </article>
      </div>
      <div class="col-md-4">
        <article class="card feature-card card-hover">
          <span class="feature-card__icon"><i class="bi bi-lightning-charge"></i></span>
          <h3>Stock al día</h3>
          <p>Consultás disponibilidad real y elegís con confianza.</p>
        </article>
      </div>
    </section>
  </div>
</template>
