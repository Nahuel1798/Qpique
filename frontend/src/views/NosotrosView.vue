<template>
  <div class="container-fluid full-height px-4">
    <div class="contenido-nosotros">
      <div class="row align-items-center gy-4">
        <div class="col-lg-6 mb-4 mb-lg-0 text-center">
          <img src="/img/FotoIndex.jpeg" alt="Tienda Qpique" class="img-fluid shadow-lg" />
        </div>
        <div class="col-lg-6">
          <h2 class="fw-bold mb-3 text-primary">Sobre Qpique</h2>
          <p class="lead text-light">
            En <strong>Qpique</strong> somos apasionados por la pesca deportiva. Desde nuestros inicios,
            nos dedicamos a brindar los mejores productos, asesoramiento personalizado y un servicio cálido para
            todos los amantes del río, el mar y la aventura.
          </p>
          <p class="text-white-50">
            Contamos con una amplia variedad de artículos de pesca: cañas, reels, boyas, anzuelos, indumentaria,
            y mucho más. Trabajamos con marcas reconocidas y productos seleccionados por expertos.
          </p>
          <p class="text-white-50">
            Nos encontramos en constante crecimiento, siempre cerca de nuestros clientes y atentos a sus
            necesidades. En Qpique, no vendemos solo artículos... ¡vendemos experiencias!
          </p>
          <p class="text-info fst-italic mt-3">Gracias por elegirnos y confiar en nosotros en cada salida de pesca.</p>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.full-height { min-height: 100vh; display: flex; align-items: center; justify-content: center; }
.contenido-nosotros {
  background: rgba(5, 18, 53, 0.699);
  backdrop-filter: blur(12px);
  border-radius: 1.5rem;
  padding: 3rem;
  box-shadow: 0 8px 32px rgba(0, 0, 0, 0.2);
  color: #fff;
  max-width: 1100px;
  width: 100%;
}
.contenido-nosotros :deep(.text-primary) { color: #00bfff !important; }
.contenido-nosotros :deep(.img-fluid) { border-radius: 1rem; }
</style>
