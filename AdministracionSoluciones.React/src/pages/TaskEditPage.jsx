import { useLocation, useParams } from 'react-router-dom'
import TaskForm from '../components/TaskForm.jsx'

export default function TaskEditPage() {
  const { solicitudId, id } = useParams()
  const { state } = useLocation()
  return <TaskForm solicitudId={solicitudId} id={id} page={state?.page} />
}
