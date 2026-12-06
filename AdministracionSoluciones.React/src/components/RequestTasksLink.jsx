import { ClipboardList } from 'lucide-react'
import { Link } from 'react-router-dom'

function RequestTasksLink({ requestId, className = '' }) {
  return (
    <Link
      className={className}
      to={`/solicitudes/${requestId}/tareas`}
      title="Administrar tareas de la solicitud"
    >
      <ClipboardList aria-hidden="true" size={17} />
      <span>Tareas</span>
    </Link>
  )
}

export default RequestTasksLink
