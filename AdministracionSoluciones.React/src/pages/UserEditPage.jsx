import { useLocation, useParams } from 'react-router-dom'
import UserForm from '../components/UserForm.jsx'

// USR4 - Pantalla "Editar usuario" (datos precargados desde la API).
export default function UserEditPage() {
  const { id } = useParams()
  const { state } = useLocation()
  return <UserForm id={id} page={state?.page} />
}
