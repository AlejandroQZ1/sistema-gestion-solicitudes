import { useSyncExternalStore } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import AppLayout from './components/AppLayout.jsx'
import CatalogoPage from './pages/CatalogoPage.jsx'
import HomePage from './pages/HomePage.jsx'
import LoginPage from './pages/LoginPage.jsx'
import RequestsPage from './pages/RequestsPage.jsx'
import { getSessionToken, isManualLogout, subscribeToSession } from './services/sessionStorage.js'
import TaskCreatePage from './pages/TaskCreatePage.jsx'
import TaskEditPage from './pages/TaskEditPage.jsx'
import TasksPage from './pages/TasksPage.jsx'
import UsersPage from './pages/UsersPage.jsx'
import UserCreatePage from './pages/UserCreatePage.jsx'
import UserEditPage from './pages/UserEditPage.jsx'
import RequestManagementPage from './pages/RequestManagementPage.jsx'
import RequestFormPage from './pages/RequestFormPage.jsx'
import BreakdownsPage from './pages/BreakdownsPage.jsx'
import BreakdownFormPage from './pages/BreakdownFormPage.jsx'

function App() {
  const token = useSyncExternalStore(subscribeToSession, getSessionToken)

  return (
    <Routes>
      <Route path="login" element={token ? <Navigate to="/" replace /> : <LoginPage />} />
      <Route element={token ? <AppLayout /> : <Navigate to="/login" replace state={{ requiereSesion: !isManualLogout() }} />}>
        <Route index element={<HomePage />} />
        <Route path="representantes" element={<CatalogoPage key="representantes" recurso="representantes" />} />
        <Route path="estados-solicitud" element={<CatalogoPage key="estados-solicitud" recurso="estados-solicitud" />} />
        <Route path="solicitudes" element={<RequestsPage />} />
        <Route path="solicitudes/administrar" element={<RequestManagementPage />} />
        <Route path="solicitudes/nueva" element={<RequestFormPage />} />
        <Route path="solicitudes/:id/editar" element={<RequestFormPage />} />
        <Route path="solicitudes/:solicitudId/desgloses" element={<BreakdownsPage />} />
        <Route path="solicitudes/:solicitudId/desgloses/nuevo" element={<BreakdownFormPage />} />
        <Route path="solicitudes/:solicitudId/desgloses/:id/editar" element={<BreakdownFormPage />} />
        <Route path="solicitudes/:solicitudId/tareas" element={<TasksPage />} />
        <Route path="solicitudes/:solicitudId/tareas/nueva" element={<TaskCreatePage />} />
        <Route path="solicitudes/:solicitudId/tareas/:id/editar" element={<TaskEditPage />} />
        <Route path="usuarios" element={<UsersPage />} />
        <Route path="usuarios/nuevo" element={<UserCreatePage />} />
        <Route path="usuarios/:id/editar" element={<UserEditPage />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App
