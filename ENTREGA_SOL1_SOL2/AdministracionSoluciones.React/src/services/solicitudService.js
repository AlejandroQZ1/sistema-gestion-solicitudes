import { requestJson } from './apiClient.js'

export function getRequests(page = 1, signal) {
  return requestJson(`/solicitudes/administracion?pagina=${page}`, { signal })
}

export function getRequestOptions(signal) {
  return requestJson('/solicitudes/administracion/opciones', { signal })
}

export function getRequest(id, signal) {
  return requestJson(`/solicitudes/administracion/${id}`, { signal })
}

export function saveRequest(id, data) {
  return requestJson(id ? `/solicitudes/administracion/${id}` : '/solicitudes/administracion', {
    method: id ? 'PUT' : 'POST',
    body: JSON.stringify(data),
  })
}

export function deleteRequest(id) {
  return requestJson(`/solicitudes/administracion/${id}`, { method: 'DELETE' })
}

export function getBreakdowns(requestId, signal) {
  return requestJson(`/solicitudes/${requestId}/desgloses`, { signal })
}

export function getBreakdown(requestId, id, signal) {
  return requestJson(`/solicitudes/${requestId}/desgloses/${id}`, { signal })
}

export function saveBreakdown(requestId, id, data) {
  return requestJson(id
    ? `/solicitudes/${requestId}/desgloses/${id}`
    : `/solicitudes/${requestId}/desgloses`, {
    method: id ? 'PUT' : 'POST',
    body: JSON.stringify(data),
  })
}

export function deleteBreakdown(requestId, id) {
  return requestJson(`/solicitudes/${requestId}/desgloses/${id}`, { method: 'DELETE' })
}
