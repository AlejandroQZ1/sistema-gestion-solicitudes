// USR4 - Llamadas HTTP al servicio REST de usuarios.
// React nunca toca la base de datos: todo pasa por la API con fetch (requestJson),
// que agrega el token JWT y usa la URL configurada en VITE_API_BASE_URL.
import { requestJson } from './apiClient.js'

const USERS_PATH = '/usuarios'

export function getUsers(page, signal) {
  return requestJson(`${USERS_PATH}?pagina=${page}&cantidad=10`, { signal })
}

export function getUser(id, signal) {
  return requestJson(`${USERS_PATH}/${id}`, { signal })
}

// POST si es nuevo, PUT si ya existe (igual que saveTask de TAR1).
export function saveUser(id, user) {
  return requestJson(id ? `${USERS_PATH}/${id}` : USERS_PATH, {
    method: id ? 'PUT' : 'POST',
    body: JSON.stringify(user),
  })
}

export function changeUserState(id, estado) {
  return requestJson(`${USERS_PATH}/${id}/estado`, {
    method: 'PATCH',
    body: JSON.stringify({ estado }),
  })
}

export function deleteUser(id) {
  return requestJson(`${USERS_PATH}/${id}`, { method: 'DELETE' })
}
