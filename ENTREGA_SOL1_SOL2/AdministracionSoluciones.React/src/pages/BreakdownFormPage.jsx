import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import MessageDialog from '../components/MessageDialog.jsx'
import { getBreakdown, getBreakdowns, saveBreakdown } from '../services/solicitudService.js'

const blank = () => ({ mes: String(new Date().getMonth() + 1), anio: String(new Date().getFullYear()), horas: '', monto: '', observaciones: '', porcentajeCobro: '100' })
const currency = (amount) => new Intl.NumberFormat('es-CR', { style: 'currency', currency: 'CRC' }).format(amount)
const hasMoreThanTwoNonZeroDecimalPlaces = (value) => (value.split('.')[1] ?? '').slice(2).replaceAll('0', '').length > 0

export default function BreakdownFormPage() {
  const { solicitudId, id } = useParams()
  const editing = Boolean(id)
  const navigate = useNavigate()
  const [form, setForm] = useState(null)
  const [request, setRequest] = useState(null)
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [errors, setErrors] = useState({})
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState('')
  const [reload, setReload] = useState(0)
  const iva = useMemo(() => Math.round((Number(form?.monto || 0) * 0.13 + Number.EPSILON) * 100) / 100, [form?.monto])
  const total = Number(form?.monto || 0) + iva

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setLoadError('')
    Promise.all([getBreakdowns(solicitudId, controller.signal), editing ? getBreakdown(solicitudId, id, controller.signal) : null])
      .then(([list, row]) => {
        setRequest(list.solicitud)
        setForm(row ? { mes: String(row.mes), anio: String(row.anio), horas: String(row.horas), monto: String(row.monto), observaciones: row.observaciones ?? '', porcentajeCobro: String(row.porcentajeCobro) } : blank())
      })
      .catch((failure) => { if (failure.name !== 'AbortError') setLoadError(failure.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [solicitudId, id, editing, reload])

  function change(name, value) {
    setForm((current) => ({ ...current, [name]: value }))
    setErrors((current) => ({ ...current, [name]: undefined }))
  }

  async function submit(event) {
    event.preventDefault()
    const next = {}
    const mes = Number(form.mes)
    const anio = Number(form.anio)
    const horas = Number(form.horas)
    const monto = Number(form.monto)
    const porcentajeCobro = Number(form.porcentajeCobro)
    if (!Number.isInteger(mes) || mes < 1 || mes > 12) next.mes = ['El mes debe estar entre 1 y 12.']
    if (!Number.isInteger(anio) || anio < 2000 || anio > 2100) next.anio = ['El año debe estar entre 2000 y 2100.']
    if (!Number.isFinite(horas) || horas < 0 || horas > 10000) next.horas = ['Las horas deben estar entre 0 y 10000.']
    if (hasMoreThanTwoNonZeroDecimalPlaces(form.horas)) next.horas = ['Las horas admiten como máximo dos decimales.']
    if (!Number.isFinite(monto) || monto < 0 || monto > 999999999999) next.monto = ['El monto debe estar entre 0 y 999999999999.']
    if (hasMoreThanTwoNonZeroDecimalPlaces(form.monto)) next.monto = ['El monto admite como máximo dos decimales.']
    if (!Number.isFinite(porcentajeCobro) || porcentajeCobro < 0 || porcentajeCobro > 100) next.porcentajeCobro = ['El porcentaje debe estar entre 0 y 100.']
    if (hasMoreThanTwoNonZeroDecimalPlaces(form.porcentajeCobro)) next.porcentajeCobro = ['El porcentaje admite como máximo dos decimales.']
    if (Array.from(form.observaciones).length > 1000) next.observaciones = ['Las observaciones no pueden exceder 1000 caracteres.']
    if (Object.keys(next).length) { setErrors(next); return }
    setSaving(true)
    setErrors({})
    try {
      const response = await saveBreakdown(solicitudId, id, { mes, anio, horas, monto, observaciones: form.observaciones || null, porcentajeCobro })
      navigate(`/solicitudes/${solicitudId}/desgloses`, { replace: true, state: { message: response?.mensaje ?? (editing ? 'El desglose se actualizó correctamente.' : 'El desglose se registró correctamente.') } })
    } catch (failure) {
      if (failure.errors) setErrors(Object.fromEntries(Object.entries(failure.errors).map(([key, value]) => [key.charAt(0).toLowerCase() + key.slice(1), value])))
      setMessage(failure.message)
    } finally { setSaving(false) }
  }

  return <section>
    <div className="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-4"><div><span className="text-uppercase small fw-bold text-primary">SOL2</span><h1 className="h3 mb-1">{editing ? 'Editar desglose' : 'Nuevo desglose'}</h1>{request && <p className="text-secondary mb-0">{request.consecutivoOficio} · {request.titulo}</p>}</div><Link className="btn btn-outline-secondary" to={`/solicitudes/${solicitudId}/desgloses`}>Volver a desgloses</Link></div>
    {loading && <div className="card card-body align-items-center py-5" aria-live="polite" aria-busy="true"><span className="spinner-border text-primary mb-3" aria-hidden="true" />Cargando formulario…</div>}
    {loadError && !loading && <div className="alert alert-danger" role="alert">{loadError} <button className="btn btn-sm btn-outline-danger ms-2" type="button" onClick={() => setReload((value) => value + 1)}>Reintentar</button></div>}
    {form && request && <form className="card card-body" onSubmit={submit} aria-busy={saving}><fieldset className="border-0 p-0 m-0" disabled={saving}><div className="row g-3">
      <div className="col-md-6"><label className="form-label" htmlFor="mes">Mes *</label><select className="form-select" id="mes" value={form.mes} onChange={(e) => change('mes', e.target.value)}>{Array.from({ length: 12 }, (_, index) => <option key={index + 1} value={index + 1}>{new Date(2000, index, 1).toLocaleString('es', { month: 'long' })}</option>)}</select>{errors.mes && <div className="small text-danger">{errors.mes.join(' ')}</div>}</div>
      <div className="col-md-6"><label className="form-label" htmlFor="anio">Año *</label><input className="form-control" id="anio" type="number" min="2000" max="2100" required value={form.anio} onChange={(e) => change('anio', e.target.value)} />{errors.anio && <div className="small text-danger">{errors.anio.join(' ')}</div>}</div>
      <div className="col-md-6"><label className="form-label" htmlFor="horas">Horas *</label><input className="form-control" id="horas" type="number" min="0" max="10000" step="0.01" required value={form.horas} onChange={(e) => change('horas', e.target.value)} />{errors.horas && <div className="small text-danger">{errors.horas.join(' ')}</div>}</div>
      <div className="col-md-6"><label className="form-label" htmlFor="monto">Monto *</label><input className="form-control" id="monto" type="number" min="0" max="999999999999" step="0.01" required value={form.monto} onChange={(e) => change('monto', e.target.value)} />{errors.monto && <div className="small text-danger">{errors.monto.join(' ')}</div>}</div>
      <div className="col-md-6"><label className="form-label" htmlFor="porcentajeCobro">Porcentaje de cobro *</label><div className="input-group"><input className="form-control" id="porcentajeCobro" type="number" min="0" max="100" step="0.01" required value={form.porcentajeCobro} onChange={(e) => change('porcentajeCobro', e.target.value)} /><span className="input-group-text">%</span></div>{errors.porcentajeCobro && <div className="small text-danger">{errors.porcentajeCobro.join(' ')}</div>}</div>
      <div className="col-12"><label className="form-label" htmlFor="observaciones">Observaciones</label><textarea className="form-control" id="observaciones" rows="3" value={form.observaciones} onChange={(e) => change('observaciones', e.target.value)} />{errors.observaciones && <div className="small text-danger">{errors.observaciones.join(' ')}</div>}</div>
      <div className="col-12"><div className="alert alert-light border mb-0 d-flex flex-wrap gap-4"><span>IVA (13%): <strong>{currency(iva)}</strong></span><span>Total: <strong>{currency(total)}</strong></span><small className="text-secondary align-self-center">Cálculos informativos; MySQL calcula y almacena estos valores.</small></div></div>
    </div><div className="d-flex justify-content-end border-top pt-3 mt-3"><button className="btn btn-primary" type="submit" disabled={saving}>{saving ? 'Guardando…' : 'Guardar desglose'}</button></div></fieldset></form>}
    {message && <MessageDialog title="Desgloses" onClose={() => setMessage('')}>{message}</MessageDialog>}
  </section>
}
