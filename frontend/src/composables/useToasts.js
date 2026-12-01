import { reactive } from 'vue'

const state = reactive({ items: [] })
let nextId = 0

function dismiss(id) {
  const index = state.items.findIndex((item) => item.id === id)
  if (index !== -1) state.items.splice(index, 1)
}

function notify(type, message) {
  if (!message) return
  const id = ++nextId
  state.items.push({ id, type, message: String(message) })
  setTimeout(() => dismiss(id), 4500)
  return id
}

export function useToasts() {
  return {
    toasts: state.items,
    dismiss,
    success: (message) => notify('success', message),
    error: (message) => notify('error', message),
    info: (message) => notify('info', message)
  }
}
