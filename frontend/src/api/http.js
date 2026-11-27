import axios from 'axios'

export const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5210'

export const api = axios.create({
  baseURL: API_URL,
  headers: { Accept: 'application/json' }
})

api.interceptors.request.use(config => {
  const token = localStorage.getItem('qpique_token')
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

api.interceptors.response.use(
  response => response,
  error => {
    const url = error.config?.url || ''
    if (error.response?.status === 401 && !url.includes('/api/auth/login') && !url.includes('/api/auth/register')) {
      localStorage.removeItem('qpique_token')
      localStorage.removeItem('qpique_user')
      if (window.location.pathname !== '/login') window.location.assign('/login')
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
