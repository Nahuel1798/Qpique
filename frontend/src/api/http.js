import axios from 'axios'

// En Docker la SPA se sirve detrás de nginx, que redirige /api y /img a la API.
// Con `same-origin` no hace falta CORS ni fijar la IP del servidor en el build.
const configuredApiUrl = import.meta.env.VITE_API_URL
export const API_URL = configuredApiUrl === 'same-origin'
  ? ''
  : (configuredApiUrl || 'http://localhost:5210')

export const api = axios.create({
  baseURL: API_URL,
  headers: { Accept: 'application/json' }
})

let refreshPromise = null

function clearSession() {
  localStorage.removeItem('qpique_token')
  localStorage.removeItem('qpique_refresh_token')
  localStorage.removeItem('qpique_user')
}

api.interceptors.request.use(config => {
  const token = localStorage.getItem('qpique_token')
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

api.interceptors.response.use(
  response => response,
  async error => {
    const original = error.config || {}
    const url = original.url || ''
    const status = error.response?.status
    const isAuthCall = url.includes('/api/auth/login') || url.includes('/api/auth/register') || url.includes('/api/auth/refresh')

    if (status === 401 && !isAuthCall && !original._retry) {
      const refreshToken = localStorage.getItem('qpique_refresh_token')
      if (!refreshToken) {
        clearSession()
        if (window.location.pathname !== '/login') window.location.assign('/login')
        return Promise.reject(error)
      }

      original._retry = true
      try {
        refreshPromise ||= api.post('/api/auth/refresh', { refreshToken }).then(({ data }) => {
          localStorage.setItem('qpique_token', data.token)
          localStorage.setItem('qpique_refresh_token', data.refreshToken)
          localStorage.setItem('qpique_user', JSON.stringify(data.user))
          return data
        }).finally(() => { refreshPromise = null })

        const data = await refreshPromise
        // Mantener el store en memoria sincronizado sin depender de imports cíclicos.
        window.dispatchEvent(new CustomEvent('qpique:session', { detail: data }))
        original.headers = original.headers || {}
        original.headers.Authorization = `Bearer ${data.token}`
        return api(original)
      } catch (refreshError) {
        clearSession()
        if (window.location.pathname !== '/login') window.location.assign('/login')
        return Promise.reject(refreshError)
      }
    }

    return Promise.reject(error)
  }
)

export function errorMessage(error) {
  const data = error?.response?.data
  if (typeof data === 'string') return data
  if (data?.message) return data.message
  if (data?.title) return data.title
  if (Array.isArray(data?.errors)) return data.errors.map(e => e.description || e.message).join('. ')
  return error?.message || 'Ocurrió un error inesperado.'
}

// Las imágenes subidas las sirve el backend; las del catálogo están en /public/img.
export function assetUrl(path) {
  if (!path) return '/img/avatar.png'
  if (/^https?:\/\//i.test(path) || path.startsWith('data:')) return path
  return `${API_URL}${path.startsWith('/') ? '' : '/'}${path}`
}
