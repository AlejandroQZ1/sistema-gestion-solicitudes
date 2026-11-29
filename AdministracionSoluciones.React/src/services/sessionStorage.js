export function getStoredUser() {
  const value = localStorage.getItem('siges_usuario')

  if (!value) {
    return null
  }

  try {
    return JSON.parse(value)
  } catch {
    localStorage.removeItem('siges_usuario')
    return null
  }
}
export function saveSession({ token, usuario }) {
  localStorage.setItem('siges_usuario', JSON.stringify(usuario))
  localStorage.setItem('siges_token', token)
  window.dispatchEvent(new Event('siges-session'))
}

export function clearSession(token) {
  if (token !== localStorage.getItem('siges_token')) return
  localStorage.removeItem('siges_token')
  localStorage.removeItem('siges_usuario')
  window.dispatchEvent(new Event('siges-session'))
}

export function getSessionToken() {
  return localStorage.getItem('siges_token')
}

export function subscribeToSession(listener) {
  window.addEventListener('storage', listener)
  window.addEventListener('siges-session', listener)
  return () => {
    window.removeEventListener('storage', listener)
    window.removeEventListener('siges-session', listener)
  }
}
