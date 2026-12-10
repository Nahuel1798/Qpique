import { createRouter, createWebHistory } from 'vue-router'
import { auth } from '../stores/auth'
import HomeView from '../views/HomeView.vue'

const routes = [
  { path: '/', name: 'home', component: HomeView },
  { path: '/nosotros', name: 'nosotros', component: () => import('../views/NosotrosView.vue') },
  { path: '/contacto', name: 'contacto', component: () => import('../views/ContactoView.vue') },
  { path: '/login', name: 'login', component: () => import('../views/LoginView.vue'), meta: { guest: true } },
  { path: '/registro', name: 'register', component: () => import('../views/RegisterView.vue'), meta: { guest: true } },
  { path: '/productos', name: 'productos', component: () => import('../views/ProductosView.vue') },
  {
    path: '/productos/nuevo',
    name: 'producto-crear',
    component: () => import('../views/ProductoCreateView.vue'),
    meta: { requiresAuth: true, roles: ['Administrador'] }
  },
  {
    path: '/ventas',
    name: 'ventas',
    component: () => import('../views/VentasView.vue'),
    meta: { requiresAuth: true, roles: ['Administrador', 'Empleado'] }
  },
  {
    path: '/ventas/nueva',
    name: 'venta-crear',
    component: () => import('../views/VentaCreateView.vue'),
    meta: { requiresAuth: true, roles: ['Administrador', 'Empleado'] }
  },
  {
    path: '/comprar',
    name: 'comprar',
    component: () => import('../views/VentaCreateView.vue'),
    meta: { requiresAuth: true, roles: ['Cliente'] }
  },
  {
    path: '/comprar/pago',
    name: 'pago',
    component: () => import('../views/PagoView.vue'),
    meta: { requiresAuth: true, roles: ['Cliente'] }
  },
  {
    path: '/mis-compras',
    name: 'mis-compras',
    component: () => import('../views/MisComprasView.vue'),
    meta: { requiresAuth: true, roles: ['Cliente'] }
  },
  {
    path: '/ventas/ganancias',
    name: 'ganancias',
    component: () => import('../views/GananciasView.vue'),
    meta: { requiresAuth: true, roles: ['Administrador'] }
  },
  {
    path: '/clientes',
    name: 'clientes',
    component: () => import('../views/ClientesView.vue'),
    meta: { requiresAuth: true, roles: ['Administrador', 'Empleado'] }
  },
  {
    path: '/roles',
    name: 'roles',
    component: () => import('../views/RolesView.vue'),
    meta: { requiresAuth: true, roles: ['Administrador'] }
  },
  {
    path: '/categorias',
    name: 'categorias',
    component: () => import('../views/CategoriasView.vue'),
    meta: { requiresAuth: true, roles: ['Administrador'] }
  },
  {
    path: '/perfil',
    name: 'perfil',
    component: () => import('../views/PerfilView.vue'),
    meta: { requiresAuth: true }
  },
  { path: '/:pathMatch(.*)*', name: 'not-found', component: () => import('../views/NotFoundView.vue') }
]

const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior: () => ({ top: 0 })
})

router.beforeEach(async (to) => {
  if (auth.state.token && !auth.state.user) {
    try {
      await auth.fetchMe()
    } catch {
      await auth.logout()
    }
  }

  if (to.meta.requiresAuth && !auth.isAuthenticated.value) {
    return { name: 'login', query: { redirect: to.fullPath } }
  }

  if (to.meta.roles && auth.isAuthenticated.value && !auth.hasRole(...to.meta.roles)) {
    return { name: 'home' }
  }

  if (to.meta.guest && auth.isAuthenticated.value) {
    return { name: 'home' }
  }
})

export default router
