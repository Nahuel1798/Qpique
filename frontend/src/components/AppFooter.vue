<template>
  <footer class="text-light pt-5 pb-3 mt-auto">
    <div class="container-fluid">
      <div class="row gy-4">
        <div class="col-md-4">
          <RouterLink to="/" class="d-flex align-items-center mb-3 text-decoration-none text-light">
            <img src="/img/QpiqueLogo.jpeg" alt="Logo Qpique"
              style="height:48px; width:48px; border-radius:50%; object-fit:cover;" class="me-2" />
            <span class="fs-4 fw-bold">Qpique</span>
          </RouterLink>
          <p class="small text-muted">
            Qpique es tu casa de pesca online, ofreciendo los mejores productos y asesoramiento para que
            disfrutes de la pesca como nunca.
          </p>
        </div>
        <div class="col-md-4">
          <h5 class="mb-3">Links útiles</h5>
          <ul class="list-unstyled">
            <li><RouterLink to="/" class="text-light text-decoration-none hover-opacity">Inicio</RouterLink></li>
            <li><RouterLink to="/nosotros" class="text-light text-decoration-none hover-opacity">Nosotros</RouterLink></li>
            <li><RouterLink to="/productos" class="text-light text-decoration-none hover-opacity">Productos</RouterLink></li>
            <li><RouterLink to="/contacto" class="text-light text-decoration-none hover-opacity">Contacto</RouterLink></li>
          </ul>
        </div>
        <div class="col-md-4">
          <h5 class="mb-3">Redes Sociales</h5>
          <div class="d-flex gap-3 fs-4">
            <a href="https://facebook.com/Qpique" class="text-light" target="_blank" rel="noopener"><i class="bi bi-facebook"></i></a>
            <a href="https://www.instagram.com/qpiquesanluis" class="text-light" target="_blank" rel="noopener"><i class="bi bi-instagram"></i></a>
            <a href="https://twitter.com/Qpique" class="text-light" target="_blank" rel="noopener"><i class="bi bi-twitter"></i></a>
            <a href="https://youtube.com/Qpique" class="text-light" target="_blank" rel="noopener"><i class="bi bi-youtube"></i></a>
          </div>
        </div>
      </div>
      <hr class="border-light mt-4" />
      <div class="text-center small text-muted">
        &copy; 2025 Qpique. Todos los derechos reservados.
      </div>
    </div>
  </footer>
</template>
