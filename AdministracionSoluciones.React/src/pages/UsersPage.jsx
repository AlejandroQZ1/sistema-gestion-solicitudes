// USR4 - Listado paginado de usuarios (máximo 10 por página), con:
// Nuevo, Editar, Eliminar (con confirmación) y Activar / Inactivar / Bloquear desde la misma fila.
import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import MessageDialog from '../components/MessageDialog.jsx'
import Pagination from '../components/Pagination.jsx'
import { changeUserState, deleteUser, getUsers } from '../services/userService.js'
import { getStoredUser } from '../services/sessionStorage.js'

const ESTADOS = [
  { valor: 'Activo', accion: 'Activar', boton: 'btn-outline-success', insignia: 'text-bg-success' },
  { valor: 'Inactivo', accion: 'Inactivar', boton: 'btn-outline-secondary', insignia: 'text-bg-secondary' },
  { valor: 'Bloqueado', accion: 'Bloquear', boton: 'btn-outline-warning', insignia: 'text-bg-warning' },
]

export default function UsersPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const [query, setQuery] = useSearchParams()
  const page = Number(query.get('pagina') ?? 1)
  const sessionUser = getStoredUser()
  const [data, setData] = useState(null)
  const [message, setMessage] = useState(location.state?.message ?? '')
  const [selected, setSelected] = useState(null)
  const [busy, setBusy] = useState(false)
  const [revision, setRevision] = useState(0)

  // Cada vez que cambia la página (o se guarda algo) se vuelve a pedir el listado a la API.
  useEffect(() => {
    const controller = new AbortController()
    getUsers(page, controller.signal)
      .then((result) => {
        // Si se borró el último de la última página, vuelve a la página anterior.
        if (result.pagina > result.totalPaginas) {
          setQuery({ pagina: result.totalPaginas }, { replace: true })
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
  }, [page, revision, setQuery])

  function closeMessage() {
    setMessage('')
    if (location.state?.message) navigate(location.pathname + location.search, { replace: true })
  }

  async function changeState(user, estado) {
    setBusy(true)
    try {
      const result = await changeUserState(user.id, estado)
      setMessage(result.mensaje)
      setRevision((value) => value + 1)
    } catch (failure) {
      setMessage(failure.message)
    } finally {
      setBusy(false)
    }
  }

  async function confirmDelete() {
    setBusy(true)
    try {
      await deleteUser(selected.id)
      setRevision((value) => value + 1)
      setMessage('El usuario se eliminó correctamente.')
    } catch (failure) {
      // 409: "No se puede eliminar un registro con datos relacionados."
      setMessage(failure.message)
    } finally {
      setSelected(null)
      setBusy(false)
    }
  }

  return (
    <section>
      <div className="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-4">
        <div>
          <h1 className="h3">Administración de usuarios</h1>
          {data && <p className="mb-0 text-muted">{data.totalRegistros} usuarios registrados</p>}
        </div>
        <Link className="btn btn-primary" to="/usuarios/nuevo">Nuevo</Link>
      </div>

      {data && (
        <div className="card card-body">
          <div className="table-responsive">
            <table className="table align-middle">
              <thead>
                <tr>
                  <th>Usuario</th><th>Nombre completo</th><th>Correo</th><th>Estado</th><th>Cambiar estado</th><th>Acciones</th>
                </tr>
              </thead>
              <tbody>
                {data.datos.map((user) => {
                  const estado = ESTADOS.find((e) => e.valor === user.estado)
                  const isMe = sessionUser?.id === user.id
                  return (
                    <tr key={user.id}>
                      <td>{user.nombreUsuario}</td>
                      <td>{user.nombreCompleto}</td>
                      <td className="text-break">{user.correo}</td>
                      <td><span className={`badge ${estado?.insignia ?? 'text-bg-light'}`}>{user.estado}</span></td>
                      <td className="text-nowrap">
                        {ESTADOS.filter((e) => e.valor !== user.estado).map((e) => (
                          <button
                            key={e.valor}
                            type="button"
                            className={`btn btn-sm ${e.boton} me-1`}
                            disabled={busy || (isMe && e.valor !== 'Activo')}
                            title={isMe ? 'No puede cambiar el estado de su propio usuario' : undefined}
                            onClick={() => changeState(user, e.valor)}
                          >
                            {e.accion}
                          </button>
                        ))}
                      </td>
                      <td className="text-nowrap">
                        <Link className="btn btn-sm btn-outline-primary me-2" to={`/usuarios/${user.id}/editar`} state={{ page }}>
                          Editar
                        </Link>
                        <button className="btn btn-sm btn-outline-danger" type="button" disabled={busy || isMe} onClick={() => setSelected(user)}>
                          Eliminar
                        </button>
                      </td>
                    </tr>
                  )
                })}
                {!data.datos.length && <tr><td colSpan="6">No hay usuarios registrados.</td></tr>}
              </tbody>
            </table>
          </div>
          <Pagination pagina={data.pagina} totalPaginas={data.totalPaginas} onChange={(pagina) => setQuery({ pagina })} />
        </div>
      )}

      {selected && (
        <MessageDialog title="Eliminar usuario" busy={busy} onClose={() => setSelected(null)} onConfirm={confirmDelete}>
          ¿Realmente desea eliminar el elemento seleccionado?
        </MessageDialog>
      )}
      {message && !selected && <MessageDialog title="Usuarios" onClose={closeMessage}>{message}</MessageDialog>}
    </section>
  )
}
