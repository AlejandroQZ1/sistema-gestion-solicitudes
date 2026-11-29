import { useParams } from 'react-router-dom'
import TaskForm from '../components/TaskForm.jsx'

export default function TaskCreatePage() {
  const { solicitudId } = useParams()
  return <TaskForm solicitudId={solicitudId} />
}
