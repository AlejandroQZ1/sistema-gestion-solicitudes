import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import MessageDialog from '../components/MessageDialog.jsx'
import { getRequest, getRequestOptions, saveRequest } from '../services/solicitudService.js'

const today = () => {
  const now = new Date()
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`
}
const blank = () => ({ consecutivoOficio: '', documentoRespuesta: '', documentoInicio: '', titulo: '', descripcion: '', representanteID: '', observaciones: '', estadoSolicitudID: '', fechaIngreso: today(), fechaRespuesta: '', fechaInicio: '' })

function Field({ name, label, errors, children, required = false }) {
  return <div className="mb-3"><label className="form-label" htmlFor={name}>{label}{required ? ' *' : ''}</label>{children}{errors[name] && <div className="small text-danger" id={`${name}-error`}>{errors[name].join(' ')}</div>}</div>
}

export default function RequestFormPage() {
  const { id } = useParams()
  const editing = Boolean(id)
  const navigate = useNavigate()
  const [form, setForm] = useState(null)
  const [options, setOptions] = useState(null)
  const [errors, setErrors] = useState({})
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState('')
  const [reload, setReload] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setLoadError('')
    Promise.all([getRequestOptions(controller.signal), editing ? getRequest(id, controller.signal) : null])
      .then(([lookups, request]) => {
        setOptions(lookups)
        setForm(request ? {
          consecutivoOficio: request.consecutivoOficio ?? '', documentoRespuesta: request.documentoRespuesta ?? '', documentoInicio: request.documentoInicio ?? '',
          titulo: request.titulo ?? '', descripcion: request.descripcion ?? '', representanteID: request.representanteID == null ? '' : String(request.representanteID),
          observaciones: request.observaciones ?? '', estadoSolicitudID: String(request.estadoSolicitudID), fechaIngreso: request.fechaIngreso?.slice(0, 10) ?? '',
          fechaRespuesta: request.fechaRespuesta?.slice(0, 10) ?? '', fechaInicio: request.fechaInicio?.slice(0, 10) ?? '',
        } : blank())
      })
      .catch((failure) => { if (failure.name !== 'AbortError') setLoadError(failure.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [id, editing, reload])

  function setField(name, value) {
    setForm((current) => ({ ...current, [name]: value }))
    setErrors((current) => ({ ...current, [name]: undefined }))
  }

  async function submit(event) {
    event.preventDefault()
    const localErrors = {}
    if (!form.consecutivoOficio.trim()) localErrors.consecutivoOficio = ['El consecutivo de oficio es obligatorio.']
    if (form.consecutivoOficio.trim().length > 100) localErrors.consecutivoOficio = ['El consecutivo no puede superar los 100 caracteres.']
    if (!form.titulo.trim()) localErrors.titulo = ['El título es obligatorio.']
    if (form.titulo.trim().length > 200) localErrors.titulo = ['El título no puede superar los 200 caracteres.']
    if (!form.fechaIngreso) localErrors.fechaIngreso = ['La fecha de ingreso es obligatoria.']
    if (form.fechaRespuesta && form.fechaRespuesta < form.fechaIngreso) localErrors.fechaRespuesta = ['La fecha de respuesta no puede ser anterior a la fecha de ingreso.']
    if (form.fechaInicio && form.fechaInicio < form.fechaIngreso) localErrors.fechaInicio = ['La fecha de inicio no puede ser anterior a la fecha de ingreso.']
    if (Object.keys(localErrors).length) { setErrors(localErrors); return }
    setSaving(true)
    setErrors({})
    try {
      const response = await saveRequest(id, {
        ...form,
        consecutivoOficio: form.consecutivoOficio.trim(),
        titulo: form.titulo.trim(),
        representanteID: form.representanteID ? Number(form.representanteID) : null,
        estadoSolicitudID: Number(form.estadoSolicitudID || 0),
        fechaRespuesta: form.fechaRespuesta || null,
        fechaInicio: form.fechaInicio || null,
        documentoRespuesta: form.documentoRespuesta || null,
        documentoInicio: form.documentoInicio || null,
        descripcion: form.descripcion || null,
        observaciones: form.observaciones || null,
      })
      navigate('/solicitudes/administrar', { replace: true, state: { message: response?.mensaje ?? (editing ? 'La solicitud se actualizó correctamente.' : 'La solicitud se creó correctamente.') } })
    } catch (failure) {
      if (failure.errors) setErrors(Object.fromEntries(Object.entries(failure.errors).map(([key, value]) => [key.charAt(0).toLowerCase() + key.slice(1), value])))
      setMessage(failure.message)
    } finally { setSaving(false) }
  }

  return <section>
    <div className="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-4"><div><span className="text-uppercase small fw-bold text-primary">Solicitudes</span><h1 className="h3 mb-1">{editing ? 'Editar solicitud' : 'Nueva solicitud'}</h1><p className="text-secondary mb-0">Los campos marcados con * son obligatorios.</p></div><Link className="btn btn-outline-secondary" to="/solicitudes">Volver al listado</Link></div>
    {loading && <div className="card card-body align-items-center py-5" aria-live="polite" aria-busy="true"><span className="spinner-border text-primary mb-3" aria-hidden="true" />Cargando formulario…</div>}
    {loadError && !loading && <div className="alert alert-danger" role="alert">{loadError} <button className="btn btn-sm btn-outline-danger ms-2" type="button" onClick={() => setReload((value) => value + 1)}>Reintentar</button></div>}
    {form && options && <form className="card card-body" onSubmit={submit} aria-busy={saving}><fieldset className="border-0 p-0 m-0" disabled={saving}>
      <div className="row g-3"><div className="col-md-6"><Field name="consecutivoOficio" label="Consecutivo de oficio" required errors={errors}><input className="form-control" maxLength="100" required value={form.consecutivoOficio} onChange={(e) => setField('consecutivoOficio', e.target.value)} /></Field></div>
      <div className="col-md-6"><Field name="titulo" label="Título" required errors={errors}><input className="form-control" maxLength="200" required value={form.titulo} onChange={(e) => setField('titulo', e.target.value)} /></Field></div>
      <div className="col-12"><Field name="descripcion" label="Descripción" errors={errors}><textarea className="form-control" rows="3" value={form.descripcion} onChange={(e) => setField('descripcion', e.target.value)} /></Field></div>
      <div className="col-md-6"><Field name="representanteID" label="Representante" errors={errors}><select className="form-select" value={form.representanteID} onChange={(e) => setField('representanteID', e.target.value)}><option value="">Sin asignar</option>{options.representantes.map((item) => <option value={item.id} key={item.id}>{item.nombre}</option>)}</select></Field></div>
      {editing && <div className="col-md-6"><Field name="estadoSolicitudID" label="Estado" required errors={errors}><select className="form-select" required value={form.estadoSolicitudID} onChange={(e) => setField('estadoSolicitudID', e.target.value)}><option value="">Seleccione estado</option>{options.estados.map((item) => <option value={item.id} key={item.id}>{item.nombre}</option>)}</select></Field></div>}
      <div className="col-md-6"><Field name="fechaIngreso" label="Fecha de ingreso" required errors={errors}><input className="form-control" type="date" required value={form.fechaIngreso} onChange={(e) => setField('fechaIngreso', e.target.value)} /></Field></div>
      <div className="col-md-6"><Field name="fechaRespuesta" label="Fecha de respuesta" errors={errors}><input className="form-control" type="date" value={form.fechaRespuesta} onChange={(e) => setField('fechaRespuesta', e.target.value)} /></Field></div>
      <div className="col-md-6"><Field name="documentoRespuesta" label="Documento de respuesta" errors={errors}><input className="form-control" maxLength="255" value={form.documentoRespuesta} onChange={(e) => setField('documentoRespuesta', e.target.value)} /></Field></div>
      <div className="col-md-6"><Field name="documentoInicio" label="Documento de inicio" errors={errors}><input className="form-control" maxLength="255" value={form.documentoInicio} onChange={(e) => setField('documentoInicio', e.target.value)} /></Field></div>
      <div className="col-md-6"><Field name="fechaInicio" label="Fecha de inicio" errors={errors}><input className="form-control" type="date" value={form.fechaInicio} onChange={(e) => setField('fechaInicio', e.target.value)} /></Field></div>
      <div className="col-12"><Field name="observaciones" label="Observaciones" errors={errors}><textarea className="form-control" rows="3" value={form.observaciones} onChange={(e) => setField('observaciones', e.target.value)} /></Field></div></div>
      {!editing && <div className="alert alert-info mb-3">El estado inicial se asignará automáticamente como <strong>NUEVA</strong>.</div>}
      <div className="d-flex justify-content-end border-top pt-3"><button className="btn btn-primary" disabled={saving} type="submit">{saving ? 'Guardando…' : 'Guardar solicitud'}</button></div>
    </fieldset></form>}
    {message && <MessageDialog title="Solicitudes" onClose={() => setMessage('')}>{message}</MessageDialog>}
  </section>
}
