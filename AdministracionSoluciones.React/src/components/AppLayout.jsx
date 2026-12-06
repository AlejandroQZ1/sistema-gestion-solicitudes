import { useState } from 'react'
import {
  ChevronLeft,
  FileText,
  LayoutDashboard,
  LogOut,
  Menu,
  Users,
  ListChecks,
} from 'lucide-react'
import { NavLink, Outlet } from 'react-router-dom'
import { getStoredUser, logout } from '../services/sessionStorage.js'
import logo from '../assets/logo-siges.svg'
import './AppLayout.css'

const menuGroups = [
  {
    label: 'Principal',
    items: [
      { to: '/', label: 'Inicio', icon: LayoutDashboard, end: true },
    ],
  },
  {
    label: 'Gestión',
    items: [
      { to: '/solicitudes', label: 'Solicitudes', icon: FileText },
      { to: '/solicitudes/administrar', label: 'Mantenimiento de solicitudes', icon: FileText },
      { to: '/representantes', label: 'Representantes', icon: Users },
      { to: '/estados-solicitud', label: 'Estados de solicitud', icon: ListChecks },
    ],
  },
  {
    label: 'Administración',
    items: [
      { to: '/usuarios', label: 'Usuarios', icon: Users },
    ],
  },
]

function getInitials(name) {
  const initials = name
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((part) => part[0])
    .join('')
    .toUpperCase()

  return initials || 'U'
}

function AppLayout() {
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [mobileOpen, setMobileOpen] = useState(false)
  const user = getStoredUser()
  const displayName = user?.nombreCompleto || 'Usuario del sistema'

  const closeMobileMenu = () => setMobileOpen(false)

  return (
    <div className={`app-frame ${sidebarCollapsed ? 'is-collapsed' : ''}`}>
      <aside
        className={`sidebar ${mobileOpen ? 'is-open' : ''}`}
        aria-label="Navegación principal"
      >
        <div className="sidebar-brand">
          <img src={logo} width="40" height="40" alt="" />
          <span className="brand-copy">
            <strong>SIGES</strong>
            <small>Adm. de solicitudes</small>
          </span>
        </div>

        <nav className="sidebar-nav">
          {menuGroups.map((group) => (
            <div className="nav-group" key={group.label}>
              <span className="nav-group-label">{group.label}</span>
              {group.items.map(({ to, label, icon: Icon, end }) => (
                <NavLink
                  className={({ isActive }) =>
                    `nav-item ${isActive ? 'is-active' : ''}`
                  }
                  end={end}
                  key={to}
                  onClick={closeMobileMenu}
                  title={sidebarCollapsed ? label : undefined}
                  to={to}
                >
                  <Icon aria-hidden="true" size={19} strokeWidth={1.9} />
                  <span>{label}</span>
                </NavLink>
              ))}
            </div>
          ))}
        </nav>

        <button
          aria-label={sidebarCollapsed ? 'Expandir menú' : 'Contraer menú'}
          className="sidebar-collapse"
          onClick={() => setSidebarCollapsed((value) => !value)}
          type="button"
        >
          <ChevronLeft aria-hidden="true" size={20} />
        </button>
      </aside>

      {mobileOpen && (
        <button
          aria-label="Cerrar menú"
          className="sidebar-backdrop"
          onClick={closeMobileMenu}
          type="button"
        />
      )}

      <div className="app-content">
        <header className="topbar">
          <button
            aria-expanded={mobileOpen}
            aria-label="Abrir menú"
            className="mobile-menu-button"
            onClick={() => setMobileOpen((value) => !value)}
            type="button"
          >
            <Menu aria-hidden="true" size={22} />
          </button>

          <div className="topbar-title">Administración de solicitudes</div>

          <div className="user-summary">
            <div className="user-copy">
              <strong>{displayName}</strong>
            </div>
            <span className="user-avatar" aria-label={`Avatar de ${displayName}`}>
              {getInitials(displayName)}
            </span>
            {/* USR1: cerrar sesión borra el token JWT guardado y vuelve al login. */}
            <button className="logout-button" type="button" onClick={logout} title="Cerrar sesión">
              <LogOut aria-hidden="true" size={18} />
              <span>Cerrar sesión</span>
            </button>
          </div>
        </header>

        <main className="page-content">
          <Outlet />
        </main>

      </div>
    </div>
  )
}

export default AppLayout
