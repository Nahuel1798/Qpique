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
  user: storedUser,
  loading: false
})

function setSession(data) {
  state.token = data.token
  state.user = data.user
  localStorage.setItem('qpique_token', data.token)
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

function logout() {
  state.token = null
  state.user = null
  localStorage.removeItem('qpique_token')
  localStorage.removeItem('qpique_user')
}

export const auth = {
  state,
  isAuthenticated: computed(() => !!state.token),
  roles: computed(() => state.user?.roles || []),
  hasRole: (...roles) => roles.some(role => (state.user?.roles || []).includes(role)),
  login,
  register,
  fetchMe,
  updateUser,
  logout,
  errorMessage
}
