import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import MessageDialog from './MessageDialog.jsx'
import { getTask, getTaskOptions, saveTask } from '../services/taskService.js'

const emptyForm = { descripcion: '', fecha: '', usuarioId: '', horas: '' }

function Field({ name, label, errors, children }) {
  return (
    <div className="mb-3">
      <label className="form-label" htmlFor={name}>{label}</label>
      {children}
      {errors[name] && <p id={`${name}-error`} className="small text-danger mb-0">{errors[name].join(' ')}</p>}
    </div>
  )
}

export default function TaskForm({ solicitudId, id, page }) {
  const navigate = useNavigate()
  const [form, setForm] = useState(null)
  const [options, setOptions] = useState(null)
  const [errors, setErrors] = useState({})
  const [message, setMessage] = useState('')
  const [saving, setSaving] = useState(false)
  const tasksUrl = `/solicitudes/${solicitudId}/tareas`
  const backUrl = id && page ? `${tasksUrl}?pagina=${page}` : tasksUrl

  useEffect(() => {
    const controller = new AbortController()
    Promise.all([
      getTaskOptions(solicitudId, controller.signal),
      id ? getTask(solicitudId, id, controller.signal) : null,
    ])
      .then(([values, task]) => {
        setOptions(values)
        setForm(task ? {
          descripcion: task.descripcion ?? '',
          fecha: task.fecha?.slice(0, 10) ?? '',
          usuarioId: String(task.usuarioId),
          horas: task.horas ?? '',
        } : { ...emptyForm, usuarioId: String(values.usuarioId) })
      })
      .catch((failure) => {
        if (failure.name !== 'AbortError') setMessage(failure.message)
      })
    return () => controller.abort()
  }, [solicitudId, id])

  function fieldProps(name) {
    return {
      id: name,
      name,
      value: form[name],
      'aria-invalid': Boolean(errors[name]),
      'aria-describedby': errors[name] ? `${name}-error` : undefined,
      onChange: (event) => {
        setForm({ ...form, [name]: event.target.value })
        setErrors({ ...errors, [name]: undefined })
      },
    }
  }

  async function submit(event) {
    event.preventDefault()
    setSaving(true)
    setErrors({})
    try {
      await saveTask(solicitudId, id, {
        descripcion: form.descripcion || null,
        fecha: form.fecha || null,
        usuarioId: form.usuarioId ? Number(form.usuarioId) : null,
        horas: form.horas === '' ? null : Number(form.horas),
      })
      navigate(backUrl, {
        replace: true,
        state: { message: id ? 'La tarea se actualizó correctamente.' : 'La tarea se creó correctamente.' },
      })
    } catch (failure) {
      if (failure.errors) setErrors(failure.errors)
      setMessage(failure.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <section>
      <div className="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-4">
        <div>
          <h1 className="h3">{id ? 'Editar tarea' : 'Nueva tarea'}</h1>
          {options && <p className="mb-0">{options.solicitud.etiqueta}</p>}
        </div>
        <Link className="btn btn-outline-secondary" to={backUrl}>Volver al listado</Link>
      </div>

      {form && (
        <form className="card card-body" onSubmit={submit}>
          <Field name="descripcion" label="Descripción de la tarea" errors={errors}>
            <textarea className="form-control" rows="4" {...fieldProps('descripcion')} />
          </Field>
          <div className="row">
            <div className="col-md-6">
              <Field name="fecha" label="Fecha" errors={errors}>
                <input className="form-control" type="date" {...fieldProps('fecha')} />
              </Field>
            </div>
            <div className="col-md-6">
              <Field name="horas" label="Horas invertidas" errors={errors}>
                <input className="form-control" type="number" step="0.01" {...fieldProps('horas')} />
              </Field>
            </div>
          </div>
          <Field name="usuarioId" label="Usuario" errors={errors}>
            <select className="form-select" required {...fieldProps('usuarioId')}>
              <option value="">Seleccione un usuario</option>
              {options.usuarios.map((usuario) => <option key={usuario.id} value={usuario.id}>{usuario.etiqueta}</option>)}
            </select>
          </Field>
          <div className="d-flex justify-content-end border-top pt-3">
            <button className="btn btn-primary" type="submit" disabled={saving}>Guardar</button>
          </div>
        </form>
      )}
      {message && <MessageDialog title="Tareas" onClose={() => setMessage('')}>{message}</MessageDialog>}
    </section>
  )
}
