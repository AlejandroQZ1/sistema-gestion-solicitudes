import { useEffect, useState } from 'react'
import MessageDialog from '../components/MessageDialog.jsx'
import Pagination from '../components/Pagination.jsx'
import RequestTasksLink from '../components/RequestTasksLink.jsx'
import { requestJson } from '../services/apiClient.js'

export default function RequestsPage() {
  const [page, setPage] = useState(1)
  const [data, setData] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    requestJson(`/solicitudes?pagina=${page}&cantidad=5`, { signal: controller.signal })
      .then(setData)
      .catch((failure) => {
        if (failure.name !== 'AbortError') setError(failure.message)
      })
    return () => controller.abort()
  }, [page])

  return (
    <section>
      <h1 className="h3 mb-4">Solicitudes</h1>
      {data && (
        <div className="card card-body">
          <div className="table-responsive">
            <table className="table align-middle">
              <thead><tr><th>Consecutivo de oficio</th><th>Título</th><th>Acciones</th></tr></thead>
              <tbody>
                {data.datos.map((solicitud) => (
                  <tr key={solicitud.id}>
                    <td>{solicitud.consecutivo}</td>
                    <td>{solicitud.titulo}</td>
                    <td>
                      <RequestTasksLink requestId={solicitud.id} className="btn btn-sm btn-outline-primary d-inline-flex align-items-center gap-2" />
                    </td>
                  </tr>
                ))}
                {!data.datos.length && <tr><td colSpan="3">No hay solicitudes registradas.</td></tr>}
              </tbody>
            </table>
          </div>
          <Pagination pagina={data.pagina} totalPaginas={data.totalPaginas} onChange={setPage} />
        </div>
      )}
      {error && <MessageDialog title="Solicitudes" onClose={() => setError('')}>{error}</MessageDialog>}
    </section>
  )
}
