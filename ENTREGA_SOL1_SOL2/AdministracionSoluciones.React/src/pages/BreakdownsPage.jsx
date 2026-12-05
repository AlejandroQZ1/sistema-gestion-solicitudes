import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { Plus, RefreshCw, Trash2 } from 'lucide-react'
import MessageDialog from '../components/MessageDialog.jsx'
import { deleteBreakdown, getBreakdowns } from '../services/solicitudService.js'

const money = (amount) => new Intl.NumberFormat('es-CR', { style: 'currency', currency: 'CRC' }).format(amount ?? 0)

export default function BreakdownsPage() {
  const { solicitudId } = useParams()
  const location = useLocation()
  const navigate = useNavigate()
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
    getBreakdowns(solicitudId, controller.signal)
      .then(setData)
      .catch((failure) => { if (failure.name !== 'AbortError') setError(failure.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [solicitudId, revision])

  async function confirmDelete() {
    setBusy(true)
    try {
      await deleteBreakdown(solicitudId, selected.id)
      setSelected(null)
      setMessage('El desglose se eliminó correctamente.')
      setRevision((value) => value + 1)
    } catch (failure) {
      setSelected(null)
      setMessage(failure.message)
    } finally { setBusy(false) }
  }

  return <section>
    <div className="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-4"><div><span className="text-uppercase small fw-bold text-primary">SOL2</span><h1 className="h3 mb-1">Administración de desgloses</h1>{data && <p className="text-secondary mb-0">{data.solicitud.consecutivoOficio} · {data.solicitud.titulo}</p>}</div><div className="d-flex gap-2"><Link className="btn btn-outline-secondary" to="/solicitudes">Volver a solicitudes</Link>{data && <Link className="btn btn-primary d-inline-flex align-items-center gap-2" to={`/solicitudes/${solicitudId}/desgloses/nuevo`}><Plus size={16} /> Agregar desglose</Link>}</div></div>
    {error && <div className="alert alert-danger" role="alert">{error} <button className="btn btn-sm btn-outline-danger ms-2" type="button" onClick={() => setRevision((value) => value + 1)}>Reintentar</button></div>}
    {loading && <div className="card card-body align-items-center py-5" aria-live="polite" aria-busy="true"><span className="spinner-border text-primary mb-3" aria-hidden="true" />Cargando desgloses…</div>}
    {!loading && data && <div className="card card-body"><div className="d-flex justify-content-between align-items-center gap-2 mb-3"><h2 className="h6 mb-0">Trabajo planificado por mes</h2><button className="btn btn-sm btn-outline-primary" type="button" onClick={() => setRevision((value) => value + 1)}><RefreshCw size={15} /> Actualizar</button></div>
      <div className="table-responsive"><table className="table table-hover align-middle"><thead><tr><th>Mes</th><th>Año</th><th>Horas</th><th>Monto</th><th>IVA (13%)</th><th>Total</th><th>% cobro</th><th>Observaciones</th><th>Acciones</th></tr></thead><tbody>
        {data.datos.map((row) => <tr key={row.id}><td>{new Date(2000, row.mes - 1, 1).toLocaleString('es', { month: 'long' })}{row.derivadoDePropuesta && <span className="badge text-bg-info ms-2">Propuesta aprobada</span>}</td><td>{row.anio}</td><td>{row.horas}</td><td>{money(row.monto)}</td><td>{money(row.iva)}</td><td className="fw-semibold">{money(row.total)}</td><td>{row.porcentajeCobro}%</td><td>{row.observaciones || '—'}</td><td><div className="d-flex gap-1"><Link className="btn btn-sm btn-outline-primary" to={`/solicitudes/${solicitudId}/desgloses/${row.id}/editar`}>Editar</Link>{row.derivadoDePropuesta ? <span className="small text-secondary align-self-center" title="Este desglose conserva su vínculo con EXT7">No eliminable</span> : <button className="btn btn-sm btn-outline-danger" aria-label={`Eliminar desglose ${row.id}`} onClick={() => setSelected(row)} type="button"><Trash2 size={15} /></button>}</div></td></tr>)}
        {!data.datos.length && <tr><td colSpan="9" className="text-center text-secondary py-4">Esta solicitud aún no tiene desgloses.</td></tr>}
      </tbody></table></div></div>}
    {selected && <MessageDialog title="Eliminar desglose" busy={busy} busyLabel="Eliminando…" onClose={() => setSelected(null)} onConfirm={confirmDelete}>¿Desea eliminar el desglose de {selected.mes}/{selected.anio}? Si tiene datos relacionados, el sistema impedirá eliminarlo.</MessageDialog>}
    {message && !selected && <MessageDialog title="Desgloses" onClose={closeMessage}>{message}</MessageDialog>}
  </section>
}
