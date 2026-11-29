import { Link } from 'react-router-dom'

export default function TaskList({ tasks, tasksUrl, page, onDelete }) {
  return (
    <div className="table-responsive">
      <table className="table align-middle">
        <thead>
          <tr><th>Descripción de la tarea</th><th>Fecha</th><th>Usuario</th><th>Horas invertidas</th><th>Acciones</th></tr>
        </thead>
        <tbody>
          {tasks.map((task) => (
            <tr key={task.id}>
              <td className="task-description">{task.descripcion || '—'}</td>
              <td className="text-nowrap">{task.fecha ? task.fecha.slice(0, 10).split('-').reverse().join('/') : '—'}</td>
              <td>{task.nombreCompleto}</td>
              <td>{task.horas?.toLocaleString('es-CR', { maximumFractionDigits: 2 }) ?? '—'}</td>
              <td className="text-nowrap">
                <Link className="btn btn-sm btn-outline-primary me-2" to={`${tasksUrl}/${task.id}/editar`} state={{ page }}>
                  Editar
                </Link>
                <button className="btn btn-sm btn-outline-danger" type="button" onClick={() => onDelete(task)}>
                  Eliminar
                </button>
              </td>
            </tr>
          ))}
          {!tasks.length && <tr><td colSpan="5">No hay tareas registradas.</td></tr>}
        </tbody>
      </table>
    </div>
  )
}
