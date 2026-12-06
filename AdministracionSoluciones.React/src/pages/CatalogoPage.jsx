import { useEffect, useState } from 'react'
import Pagination from '../components/Pagination.jsx'
import { eliminarCatalogo, guardarCatalogo, listarCatalogo } from '../services/catalogoService.js'

export default function CatalogoPage({ recurso }) {
  const representantes = recurso === 'representantes'
  const titulo = representantes ? 'Representantes' : 'Estados de solicitud'
  const campo = representantes ? 'email' : 'identificador'
  const etiqueta = representantes ? 'Correo electrónico' : 'Identificador'

  const [consulta, setConsulta] = useState({ pagina: 1 })
  const [lista, setLista] = useState(null)
  const [formulario, setFormulario] = useState(null)
  const [porEliminar, setPorEliminar] = useState(null)
  const [ocupado, setOcupado] = useState(false)
  const [error, setError] = useState('')
  const [errorAccion, setErrorAccion] = useState('')
  const [mensaje, setMensaje] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    listarCatalogo(recurso, consulta.pagina, controller.signal)
      .then((datos) => {
        if (!controller.signal.aborted) {
          setLista({ consulta, datos })
          setError('')
        }
      })
      .catch((fallo) => {
        if (!controller.signal.aborted) {
          setLista({ consulta, datos: null })
          setError(fallo.message)
        }
      })
    return () => controller.abort()
  }, [recurso, consulta])

  const datos = lista?.consulta === consulta ? lista.datos : null
  const cargando = lista?.consulta !== consulta
  const cambiarPagina = (pagina) => setConsulta({ pagina })

  function abrirFormulario(item) {
    setMensaje('')
    setErrorAccion('')
    setFormulario(item
      ? { id: item.id, nombre: item.nombre, valor: item[campo] }
      : { id: null, nombre: '', valor: '' })
  }

  async function guardar(event) {
    event.preventDefault()
    setOcupado(true)
    setErrorAccion('')
    try {
      await guardarCatalogo(recurso, formulario.id, {
        nombre: formulario.nombre,
        [campo]: formulario.valor,
      })
      setFormulario(null)
      setMensaje(formulario.id ? 'Cambios guardados.' : 'Registro creado.')
      cambiarPagina(datos?.pagina ?? consulta.pagina)
    } catch (fallo) {
      setErrorAccion(fallo.message)
    } finally {
      setOcupado(false)
    }
  }

  async function eliminar() {
    setOcupado(true)
    setErrorAccion('')
    try {
      await eliminarCatalogo(recurso, porEliminar.id)
      setPorEliminar(null)
      setMensaje('Registro eliminado.')
      cambiarPagina(datos?.pagina ?? consulta.pagina)
    } catch (fallo) {
      setErrorAccion(fallo.message)
    } finally {
      setOcupado(false)
    }
  }

  const accionAbierta = Boolean(formulario || porEliminar)

  return (
    <section className="card shadow-sm">
      <div className="card-body">
        <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
          <h1 className="h3 m-0">{titulo}</h1>
          <button type="button" className="btn btn-primary" disabled={accionAbierta}
            onClick={() => abrirFormulario(null)}>Nuevo registro</button>
        </div>

        {mensaje && <div role="status" className="alert alert-success">{mensaje}</div>}
        {errorAccion && accionAbierta && <div role="alert" className="alert alert-danger">{errorAccion}</div>}

        {formulario && (
          <form className="border rounded p-3 mb-3" onSubmit={guardar}>
            <h2 className="h5">{formulario.id ? 'Editar registro' : 'Crear registro'}</h2>
            <fieldset disabled={ocupado}>
              <label className="form-label w-100">
                Nombre
                <input className="form-control" value={formulario.nombre} required maxLength={150}
                  onChange={(event) => setFormulario({ ...formulario, nombre: event.target.value })} />
              </label>
              <label className="form-label w-100">
                {etiqueta}
                <input className="form-control" value={formulario.valor} required
                  type={representantes ? 'email' : 'text'} maxLength={representantes ? 150 : 50}
                  onChange={(event) => setFormulario({ ...formulario, valor: event.target.value })} />
              </label>
              <div className="d-flex gap-2">
                <button className="btn btn-primary" type="submit">Guardar</button>
                <button className="btn btn-outline-secondary" type="button"
                  onClick={() => setFormulario(null)}>Cancelar</button>
              </div>
            </fieldset>
          </form>
        )}

        {porEliminar && (
          <div className="alert alert-warning">
            <p>¿Desea eliminar a <strong>{porEliminar.nombre}</strong>?</p>
            <div className="d-flex gap-2">
              <button type="button" className="btn btn-danger" disabled={ocupado}
                onClick={eliminar}>Confirmar eliminación</button>
              <button type="button" className="btn btn-outline-secondary" disabled={ocupado}
                onClick={() => setPorEliminar(null)}>Cancelar</button>
            </div>
          </div>
        )}

        {cargando && <p role="status">Cargando registros…</p>}
        {!cargando && error && (
          <div role="alert" className="alert alert-danger">
            {error}{' '}
            <button type="button" className="btn btn-sm btn-outline-danger"
              onClick={() => cambiarPagina(consulta.pagina)}>Reintentar</button>
          </div>
        )}
        {datos && (
          <>
            <div className="table-responsive">
              <table className="table table-hover align-middle">
                <thead><tr><th>Nombre</th><th>{etiqueta}</th><th>Acciones</th></tr></thead>
                <tbody>
                  {datos.items.length === 0 && <tr><td colSpan={3}>No hay registros.</td></tr>}
                  {datos.items.map((item) => (
                    <tr key={item.id}>
                      <td>{item.nombre}</td>
                      <td>{item[campo]}</td>
                      <td>
                        <div className="d-flex flex-wrap gap-2">
                          <button type="button" className="btn btn-sm btn-outline-primary"
                            disabled={accionAbierta} onClick={() => abrirFormulario(item)}>Editar</button>
                          <button type="button" className="btn btn-sm btn-outline-danger"
                            disabled={accionAbierta} onClick={() => {
                              setMensaje('')
                              setErrorAccion('')
                              setPorEliminar(item)
                            }}>Eliminar</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {!accionAbierta && <Pagination pagina={datos.pagina} totalPaginas={datos.totalPaginas}
              onChange={cambiarPagina} />}
          </>
        )}
      </div>
    </section>
  )
}
