import { clearSession } from './sessionStorage.js'

const DEFAULT_API_BASE_URL = 'https://localhost:7261/api/v1'

export const API_BASE_URL = (
  import.meta.env.VITE_API_BASE_URL?.trim() || DEFAULT_API_BASE_URL
).replace(/\/$/, '')

function getErrorMessage(payload, status) {
  if (payload && typeof payload === 'object') {
    if (typeof payload.detail === 'string' && payload.detail.trim()) {
      return payload.detail
    }

    if (typeof payload.message === 'string' && payload.message.trim()) {
      return payload.message
    }
    if (typeof payload.mensaje === 'string' && payload.mensaje.trim()) {
      return payload.mensaje
    }

    if (payload.errors && typeof payload.errors === 'object') {
      const firstError = Object.values(payload.errors).flat()[0]
      if (typeof firstError === 'string') {
        return firstError
      }
    }
  }

  return `La solicitud no pudo completarse (HTTP ${status}).`
}

export async function requestJson(path, { authenticated = true, ...options } = {}) {
  const token = authenticated ? localStorage.getItem('siges_token') : null
  const headers = new Headers(options.headers)

  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }

  if (token && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  let response
  try {
    response = await fetch(`${API_BASE_URL}${path}`, {
      ...options,
      headers,
    })
  } catch (error) {
    if (error.name === 'AbortError') {
      throw error
    }

    throw new Error('No se pudo establecer comunicación con la API.')
  }

  if (response.status === 204) {
    return null
  }

  const contentType = response.headers.get('content-type') ?? ''
  const payload = /[/+]json\b/i.test(contentType)
    ? await response.json().catch(() => null)
    : await response.text().catch(() => null)

  if (!response.ok) {
    if (response.status === 401 && authenticated) clearSession(token)
    const requestError = new Error(getErrorMessage(payload, response.status))
    requestError.status = response.status
    requestError.payload = payload
    requestError.errors = payload?.errors ?? null
    throw requestError
  }

  return payload
}
