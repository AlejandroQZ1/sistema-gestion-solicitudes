import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import MessageDialog from '../components/MessageDialog.jsx'
import TaskList from '../components/TaskList.jsx'
import Pagination from '../components/Pagination.jsx'
import { deleteTask, getTasks } from '../services/taskService.js'

export default function TasksPage() {
  const { solicitudId } = useParams()
  const location = useLocation()
  const navigate = useNavigate()
  const [query, setQuery] = useSearchParams()
  const page = query.get('pagina') ?? 1
  const [data, setData] = useState(null)
  const [message, setMessage] = useState(location.state?.message ?? '')
  const [selected, setSelected] = useState(null)
  const [deleting, setDeleting] = useState(false)
  const [revision, setRevision] = useState(0)
  const tasksUrl = `/solicitudes/${solicitudId}/tareas`

  useEffect(() => {
    const controller = new AbortController()
    getTasks(solicitudId, page, controller.signal)
      .then((result) => {
        if (result.tareas.pagina > result.tareas.totalPaginas) {
          setQuery({ pagina: result.tareas.totalPaginas }, { replace: true })
          return
        }
        setData(result)
      })
      .catch((failure) => {
        if (failure.name !== 'AbortError') {
          setData(null)
          setMessage(failure.message)
        }
      })
    return () => controller.abort()
  }, [solicitudId, page, revision, setQuery])

  function closeMessage() {
    setMessage('')
    if (location.state?.message) navigate(location.pathname + location.search, { replace: true })
  }

  async function confirmDelete() {
    setDeleting(true)
    try {
      await deleteTask(solicitudId, selected.id)
      setRevision((value) => value + 1)
      setMessage('La tarea se eliminó correctamente.')
    } catch (failure) {
      setMessage(failure.message)
    } finally {
      setSelected(null)
      setDeleting(false)
    }
  }

  return (
    <section>
      <div className="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-4">
        <div>
          <h1 className="h3">Administración de tareas</h1>
          {data && <p className="mb-0">{data.solicitud.etiqueta}</p>}
        </div>
        <div className="d-flex gap-2 flex-wrap">
          <Link className="btn btn-outline-secondary" to="/solicitudes">Volver a solicitudes</Link>
          {data && <Link className="btn btn-primary" to={`${tasksUrl}/nueva`}>Nuevo</Link>}
        </div>
      </div>

      {data && (
        <div className="card card-body">
          <TaskList tasks={data.tareas.datos} tasksUrl={tasksUrl} page={page} onDelete={setSelected} />
          <Pagination pagina={data.tareas.pagina} totalPaginas={data.tareas.totalPaginas} onChange={(pagina) => setQuery({ pagina })} />
        </div>
      )}
      {selected && (
        <MessageDialog title="Eliminar tarea" busy={deleting} onClose={() => setSelected(null)} onConfirm={confirmDelete}>
          ¿Realmente desea eliminar el elemento seleccionado?
        </MessageDialog>
      )}
      {message && !selected && <MessageDialog title="Tareas" onClose={closeMessage}>{message}</MessageDialog>}
    </section>
  )
}
