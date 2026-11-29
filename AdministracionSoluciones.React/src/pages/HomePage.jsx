import logo from '../assets/logo-siges.svg'
import { getStoredUser } from '../services/sessionStorage.js'

export default function HomePage() {
  const usuario = getStoredUser()
  return (
    <section className="card card-body text-center align-items-center py-5">
      <img src={logo} width="88" height="88" alt="Logo SIGES" className="mb-3" />
      <h1 className="h3 mb-0">Bienvenido, {usuario?.nombreCompleto}</h1>
    </section>
  )
}
