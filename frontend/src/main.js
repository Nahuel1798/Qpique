import { createApp } from 'vue'
import 'bootstrap/dist/css/bootstrap.min.css'
import 'bootstrap-icons/font/bootstrap-icons.css'
import * as bootstrap from 'bootstrap'
import App from './App.vue'
import router from './router'
import './assets/site.css'

// Varias vistas usan la API de Bootstrap (modales) desde el DOM.
window.bootstrap = bootstrap

createApp(App).use(router).mount('#app')
