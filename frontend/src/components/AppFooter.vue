<script setup>
const year = new Date().getFullYear()
</script>

<template>
  <footer class="app-footer mt-auto">
    <div class="container">
      <div class="row gy-4 py-5">
        <div class="col-md-5">
          <RouterLink class="brand" to="/" aria-label="Qpique - Inicio">
            <img src="/img/Qpiquelogo1.jpg" alt="" class="brand__logo" />
            <span>
              <span class="brand__name">Qpique</span>
              <span class="brand__tagline">Casa de pesca</span>
            </span>
          </RouterLink>
          <p class="text-muted small mt-3 mb-0 max-w-380">
            Productos, asesoramiento y todo lo que necesitás para disfrutar de la pesca. Tu próxima salida empieza acá.
          </p>
        </div>

        <div class="col-6 col-md-3">
          <h2 class="footer-title">Explorar</h2>
          <ul class="list-unstyled footer-links">
            <li><RouterLink to="/">Inicio</RouterLink></li>
            <li><RouterLink to="/productos">Productos</RouterLink></li>
            <li><RouterLink to="/nosotros">Nosotros</RouterLink></li>
            <li><RouterLink to="/contacto">Contacto</RouterLink></li>
          </ul>
        </div>

        <div class="col-6 col-md-4">
          <h2 class="footer-title">Estamos donde nos necesitás</h2>
          <p class="text-muted small mb-2"><i class="bi bi-geo-alt me-2"></i>San Luis, Argentina</p>
          <p class="text-muted small mb-3"><i class="bi bi-chat-dots me-2"></i>Respuesta rápida por redes sociales</p>
          <div class="d-flex gap-2">
            <a class="icon-btn" href="https://www.instagram.com/qpiquesanluis" target="_blank" rel="noopener"
              aria-label="Instagram"><i class="bi bi-instagram"></i></a>
            <a class="icon-btn" href="https://facebook.com/Qpique" target="_blank" rel="noopener"
              aria-label="Facebook"><i class="bi bi-facebook"></i></a>
            <a class="icon-btn" href="https://youtube.com/Qpique" target="_blank" rel="noopener"
              aria-label="YouTube"><i class="bi bi-youtube"></i></a>
          </div>
        </div>
      </div>
      <div class="footer-bottom py-3 text-center text-muted small">
        &copy; {{ year }} Qpique. Todos los derechos reservados.
      </div>
    </div>
  </footer>
</template>
