import { computed, reactive } from 'vue'
import { api, errorMessage } from '../api/http'

const storedUser = (() => {
  try {
    return JSON.parse(localStorage.getItem('qpique_user') || 'null')
  } catch {
    return null
  }
})()

const state = reactive({
  token: localStorage.getItem('qpique_token'),
  refreshToken: localStorage.getItem('qpique_refresh_token'),
  user: storedUser,
  loading: false
})

function setSession(data) {
  state.token = data.token
  state.refreshToken = data.refreshToken
  state.user = data.user
  localStorage.setItem('qpique_token', data.token)
  localStorage.setItem('qpique_refresh_token', data.refreshToken)
  localStorage.setItem('qpique_user', JSON.stringify(data.user))
}

async function login(credentials) {
  state.loading = true
  try {
    const { data } = await api.post('/api/auth/login', credentials)
    setSession(data)
    return data
  } finally {
    state.loading = false
  }
}

async function register(dto) {
  state.loading = true
  try {
    const { data } = await api.post('/api/auth/register', dto)
    setSession(data)
    return data
  } finally {
    state.loading = false
  }
}

async function fetchMe() {
  if (!state.token) return null
  const { data } = await api.get('/api/auth/me')
  state.user = data
  localStorage.setItem('qpique_user', JSON.stringify(data))
  return data
}

function updateUser(user) {
  state.user = user
  localStorage.setItem('qpique_user', JSON.stringify(user))
}

function clearSession() {
  state.token = null
  state.refreshToken = null
  state.user = null
  localStorage.removeItem('qpique_token')
  localStorage.removeItem('qpique_refresh_token')
  localStorage.removeItem('qpique_user')
}

async function logout() {
  const refreshToken = state.refreshToken
  clearSession()
  if (refreshToken) {
    try { await api.post('/api/auth/logout', { refreshToken }) } catch {}
  }
}

if (typeof window !== 'undefined') {
  window.addEventListener('qpique:session', (e) => {
    const data = e.detail
    if (data?.token) state.token = data.token
    if (data?.refreshToken) state.refreshToken = data.refreshToken
    if (data?.user) state.user = data.user
  })
}

const isAuthenticated = computed(() => !!state.token)
const roles = computed(() => state.user?.roles || [])
const hasRole = (...r) => r.some(role => (state.user?.roles || []).includes(role))
const isAdmin = computed(() => hasRole('Administrador'))
const isStaff = computed(() => hasRole('Administrador', 'Empleado'))
const isCliente = computed(() => hasRole('Cliente') && !hasRole('Administrador', 'Empleado'))

export const auth = {
  state,
  isAuthenticated,
  roles,
  hasRole,
  isAdmin,
  isStaff,
  isCliente,
  getToken: () => state.token,
  getRefreshToken: () => state.refreshToken,
  login,
  register,
  fetchMe,
  updateUser,
  logout,
  errorMessage
}
