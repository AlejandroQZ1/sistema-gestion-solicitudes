import { useEffect, useState } from 'react'
import { useLocation } from 'react-router-dom'
import logo from '../assets/logo-siges.svg'
import MessageDialog from '../components/MessageDialog.jsx'
import { requestJson } from '../services/apiClient.js'
import { resetManualLogout, saveSession } from '../services/sessionStorage.js'

export default function LoginPage() {
  const { state } = useLocation()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  // Después de mostrar el login, cualquier acceso sin sesión vuelve a mostrar el aviso.
  useEffect(() => resetManualLogout(), [])

  async function submit(event) {
    event.preventDefault()
    const datos = Object.fromEntries(new FormData(event.currentTarget))
    setBusy(true)
    try {
      const sesion = await requestJson('/sesion', {
        authenticated: false,
        method: 'POST',
        body: JSON.stringify(datos),
      })
      saveSession(sesion)
    } catch (failure) {
      setError(failure.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="login-page">
      <form className="card card-body shadow-sm p-4 w-100" onSubmit={submit}>
        <img src={logo} width="72" height="72" alt="Logo SIGES" className="mx-auto mb-3" />
        <h1 className="h4 text-center mb-4">Iniciar sesión</h1>
        {state?.requiereSesion && (
          <p className="alert alert-info">Por favor inicie sesión para utilizar el sistema</p>
        )}
        <label className="form-label" htmlFor="login-user">Usuario</label>
        <input className="form-control mb-3" name="nombreUsuario" id="login-user" autoComplete="username" />
        <label className="form-label" htmlFor="login-password">Contraseña</label>
        <input className="form-control mb-4" type="password" name="contrasena" id="login-password" autoComplete="current-password" />
        <button type="submit" className="btn btn-primary" disabled={busy}>Aceptar</button>
      </form>
      {error && <MessageDialog title="Inicio de sesión" onClose={() => setError('')}>{error}</MessageDialog>}
    </main>
  )
}
