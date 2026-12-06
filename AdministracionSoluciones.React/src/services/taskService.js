import { requestJson } from './apiClient.js'

function taskPath(requestId) {
  return `/solicitudes/${requestId}/tareas`
}

export function getTasks(requestId, page, signal) {
  return requestJson(`${taskPath(requestId)}?pagina=${page}&cantidad=10`, { signal })
}

export function getTaskOptions(requestId, signal) {
  return requestJson(`${taskPath(requestId)}/opciones`, { signal })
}

export function getTask(requestId, taskId, signal) {
  return requestJson(`${taskPath(requestId)}/${taskId}`, { signal })
}

export function saveTask(requestId, taskId, task) {
  return requestJson(taskId ? `${taskPath(requestId)}/${taskId}` : taskPath(requestId), {
    method: taskId ? 'PUT' : 'POST',
    body: JSON.stringify(task),
  })
}

export function deleteTask(requestId, taskId) {
  return requestJson(`${taskPath(requestId)}/${taskId}`, { method: 'DELETE' })
}
