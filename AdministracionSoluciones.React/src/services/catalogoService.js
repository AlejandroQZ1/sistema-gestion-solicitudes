import { requestJson } from './apiClient.js'

export function listarCatalogo(recurso, pagina, signal) {
  return requestJson(`/${recurso}?pagina=${pagina}`, { signal })
}

export function guardarCatalogo(recurso, id, datos) {
  const ruta = id ? `/${recurso}/${id}` : `/${recurso}`
  return requestJson(ruta, {
    method: id ? 'PUT' : 'POST',
    body: JSON.stringify(datos),
  })
}

export function eliminarCatalogo(recurso, id) {
  return requestJson(`/${recurso}/${id}`, { method: 'DELETE' })
}
