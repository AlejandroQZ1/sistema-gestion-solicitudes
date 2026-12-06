import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { FilePlus2, Pencil, RefreshCw, Trash2 } from 'lucide-react'
import MessageDialog from '../components/MessageDialog.jsx'
import RequestTasksLink from '../components/RequestTasksLink.jsx'
import Pagination from '../components/Pagination.jsx'
import { deleteRequest, getRequests } from '../services/solicitudService.js'

export default function RequestManagementPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const [page, setPage] = useState(1)
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [revision, setRevision] = useState(0)
  const [selected, setSelected] = useState(null)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState(location.state?.message ?? '')

  function closeMessage() {
    setMessage('')
    if (location.state?.message) navigate(location.pathname, { replace: true, state: null })
  }

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setError('')
    getRequests(page, controller.signal)
      .then((result) => {
        if (result.pagina > result.totalPaginas) {
          setPage(result.totalPaginas)
          return
        }
        setData(result)
      })
      .catch((failure) => { if (failure.name !== 'AbortError') setError(failure.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [page, revision])

  async function confirmDelete() {
    setBusy(true)
    try {
      await deleteRequest(selected.id)
      setSelected(null)
      setMessage('La solicitud se eliminó correctamente.')
      setRevision((value) => value + 1)
    } catch (failure) {
      setSelected(null)
      setMessage(failure.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <section>
      <div className="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-4">
        <div>
          <span className="text-uppercase small fw-bold text-primary">Gestión</span>
          <h1 className="h3 mb-1">Mantenimiento de solicitudes</h1>
          <p className="text-secondary mb-0">Registro, seguimiento y desglose mensual de solicitudes.</p>
        </div>
        <div className="d-flex flex-wrap gap-2">
          <button className="btn btn-outline-primary d-inline-flex align-items-center gap-2" disabled={loading} onClick={() => setRevision((value) => value + 1)} type="button">
            <RefreshCw aria-hidden="true" size={16} /> Actualizar
          </button>
          <Link className="btn btn-primary d-inline-flex align-items-center gap-2" to="/solicitudes/nueva">
            <FilePlus2 aria-hidden="true" size={16} /> Nueva solicitud
          </Link>
        </div>
      </div>
      {error && <div className="alert alert-danger" role="alert">{error} <button className="btn btn-sm btn-outline-danger ms-2" type="button" onClick={() => setRevision((value) => value + 1)}>Reintentar</button></div>}
      {loading && <div className="card card-body align-items-center py-5" aria-live="polite" aria-busy="true"><span className="spinner-border text-primary mb-3" aria-hidden="true" />Cargando solicitudes…</div>}
      {!loading && data && (
        <div className="card card-body">
          <div className="d-flex justify-content-between align-items-center gap-2 mb-3"><h2 className="h6 mb-0">Solicitudes registradas</h2><span className="badge text-bg-light">{data.totalRegistros} registros</span></div>
          <div className="table-responsive">
            <table className="table table-hover align-middle mb-0">
              <thead><tr><th>Consecutivo</th><th>Título</th><th>Representante</th><th>Estado</th><th>Ingreso</th><th>Acciones</th></tr></thead>
              <tbody>
                {data.datos.map((request) => (
                  <tr key={request.id}>
                    <td className="fw-semibold">{request.consecutivoOficio}</td><td>{request.titulo}</td><td>{request.nombreRepresentante || 'Sin asignar'}</td>
                    <td><span className={`badge ${request.identificadorEstado === 'VENCIDA' ? 'text-bg-danger' : request.venceHoy ? 'text-bg-warning' : request.identificadorEstado === 'NUEVA' ? 'text-bg-success' : 'text-bg-secondary'}`}>{request.nombreEstado}</span></td>
                    <td>{request.fechaIngreso?.slice(0, 10)}</td>
                    <td><div className="d-flex flex-wrap gap-1">
                      <Link className="btn btn-sm btn-outline-primary" title="Editar solicitud" aria-label={`Editar ${request.consecutivoOficio}`} to={`/solicitudes/${request.id}/editar`}><Pencil size={15} /></Link>
                      <RequestTasksLink requestId={request.id} className="btn btn-sm btn-outline-primary d-inline-flex align-items-center gap-2" />
                      <Link className="btn btn-sm btn-outline-secondary" to={`/solicitudes/${request.id}/desgloses`}>Desgloses</Link>
                      <button className="btn btn-sm btn-outline-danger" title="Eliminar solicitud" aria-label={`Eliminar ${request.consecutivoOficio}`} onClick={() => setSelected(request)} type="button"><Trash2 size={15} /></button>
                    </div></td>
                  </tr>
                ))}
                {!data.datos.length && <tr><td className="text-center text-secondary py-4" colSpan="6">No hay solicitudes registradas.</td></tr>}
              </tbody>
            </table>
          </div>
          <div className="border-top mt-3 pt-3"><Pagination pagina={data.pagina} totalPaginas={data.totalPaginas} onChange={setPage} /></div>
        </div>
      )}
      {selected && <MessageDialog title="Eliminar solicitud" busy={busy} busyLabel="Eliminando…" onClose={() => setSelected(null)} onConfirm={confirmDelete}>¿Desea eliminar la solicitud “{selected.consecutivoOficio}”? Solo se podrá eliminar si no tiene datos relacionados.</MessageDialog>}
      {message && !selected && <MessageDialog title="Solicitudes" onClose={closeMessage}>{message}</MessageDialog>}
    </section>
  )
}
