// USR4 - Formulario para crear y editar usuarios.
// Sin "id" crea (POST); con "id" carga los datos actuales y actualiza (PUT).
import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import MessageDialog from './MessageDialog.jsx'
import { getUser, saveUser } from '../services/userService.js'

const ESTADOS = ['Activo', 'Inactivo', 'Bloqueado']
const emptyForm = { nombreUsuario: '', nombreCompleto: '', correo: '', contrasena: '', estado: 'Activo' }

function Field({ name, label, errors, help, children }) {
  return (
    <div className="mb-3">
      <label className="form-label" htmlFor={name}>{label}</label>
      {children}
      {help && <div className="form-text">{help}</div>}
      {errors[name] && <p id={`${name}-error`} className="small text-danger mb-0">{errors[name].join(' ')}</p>}
    </div>
  )
}

export default function UserForm({ id, page }) {
  const navigate = useNavigate()
  const [form, setForm] = useState(id ? null : emptyForm)
  const [errors, setErrors] = useState({})
  const [message, setMessage] = useState('')
  const [saving, setSaving] = useState(false)
  const backUrl = page ? `/usuarios?pagina=${page}` : '/usuarios'

  // Al editar, trae el usuario de la API para precargar el formulario.
  useEffect(() => {
    if (!id) return undefined
    const controller = new AbortController()
    getUser(id, controller.signal)
      .then((user) => setForm({
        nombreUsuario: user.nombreUsuario,
        nombreCompleto: user.nombreCompleto,
        correo: user.correo,
        contrasena: '', // la API nunca devuelve la contraseña
        estado: user.estado,
      }))
      .catch((failure) => {
        if (failure.name !== 'AbortError') setMessage(failure.message)
      })
    return () => controller.abort()
  }, [id])

  function fieldProps(name) {
    return {
      id: name,
      name,
      value: form[name],
      className: `form-control ${errors[name] ? 'is-invalid' : ''}`,
      'aria-invalid': Boolean(errors[name]),
      'aria-describedby': errors[name] ? `${name}-error` : undefined,
      onChange: (event) => {
        setForm({ ...form, [name]: event.target.value })
        setErrors({ ...errors, [name]: undefined })
      },
    }
  }

  // Validación rápida en pantalla. La validación que manda es la de la API.
  function validate() {
    const found = {}
    if (!form.nombreUsuario.trim()) found.nombreUsuario = ['El nombre de usuario es requerido.']
    if (!form.nombreCompleto.trim()) found.nombreCompleto = ['El nombre completo es requerido.']
    if (!form.correo.trim()) found.correo = ['El correo es requerido.']
    if (!id && !form.contrasena) found.contrasena = ['La contraseña es requerida.']
    if (!form.estado) found.estado = ['El estado es requerido.']
    return found
  }

  async function submit(event) {
    event.preventDefault()
    const found = validate()
    if (Object.keys(found).length) {
      setErrors(found)
      setMessage('Todos los datos son requeridos.')
      return
    }

    setSaving(true)
    setErrors({})
    try {
      await saveUser(id, {
        nombreUsuario: form.nombreUsuario,
        nombreCompleto: form.nombreCompleto,
        correo: form.correo,
        contrasena: form.contrasena || null,
        estado: form.estado,
      })
      // Vuelve al listado con el mensaje de éxito.
      navigate(backUrl, {
        replace: true,
        state: { message: id ? 'El usuario se actualizó correctamente.' : 'El usuario se creó correctamente.' },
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
        <h1 className="h3 mb-0">{id ? 'Editar usuario' : 'Nuevo usuario'}</h1>
        <Link className="btn btn-outline-secondary" to={backUrl}>Volver al listado</Link>
      </div>

      {form && (
        <form className="card card-body" onSubmit={submit} noValidate>
          <div className="row">
            <div className="col-md-6">
              <Field name="nombreUsuario" label="Nombre de usuario" errors={errors}>
                <input maxLength="50" autoComplete="off" {...fieldProps('nombreUsuario')} />
              </Field>
            </div>
            <div className="col-md-6">
              <Field name="nombreCompleto" label="Nombre completo" errors={errors}>
                <input maxLength="150" {...fieldProps('nombreCompleto')} />
              </Field>
            </div>
            <div className="col-md-6">
              <Field name="correo" label="Correo" errors={errors}>
                <input type="email" maxLength="150" {...fieldProps('correo')} />
              </Field>
            </div>
            <div className="col-md-6">
              <Field
                name="contrasena"
                label="Contraseña"
                errors={errors}
                help={id ? 'Déjela en blanco para conservar la contraseña actual.' : 'Se guarda cifrada con AES-GCM 256.'}
              >
                <input type="password" maxLength="100" autoComplete="new-password" {...fieldProps('contrasena')} />
              </Field>
            </div>
            <div className="col-md-6">
              <Field name="estado" label="Estado" errors={errors}>
                <select {...fieldProps('estado')} className={`form-select ${errors.estado ? 'is-invalid' : ''}`}>
                  {ESTADOS.map((estado) => <option key={estado} value={estado}>{estado}</option>)}
                </select>
              </Field>
            </div>
          </div>
          <div className="d-flex justify-content-end gap-2 border-top pt-3">
            <Link className="btn btn-outline-secondary" to={backUrl}>Regresar</Link>
            <button className="btn btn-primary" type="submit" disabled={saving}>Guardar</button>
          </div>
        </form>
      )}
      {message && <MessageDialog title="Usuarios" onClose={() => setMessage('')}>{message}</MessageDialog>}
    </section>
  )
}
