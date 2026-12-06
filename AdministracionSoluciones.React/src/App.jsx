import { useSyncExternalStore } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import AppLayout from './components/AppLayout.jsx'
import CatalogoPage from './pages/CatalogoPage.jsx'
import HomePage from './pages/HomePage.jsx'
import LoginPage from './pages/LoginPage.jsx'
import RequestsPage from './pages/RequestsPage.jsx'
import { getSessionToken, subscribeToSession } from './services/sessionStorage.js'
import TaskCreatePage from './pages/TaskCreatePage.jsx'
import TaskEditPage from './pages/TaskEditPage.jsx'
import TasksPage from './pages/TasksPage.jsx'

function App() {
  const token = useSyncExternalStore(subscribeToSession, getSessionToken)

  return (
    <Routes>
      <Route path="login" element={token ? <Navigate to="/" replace /> : <LoginPage />} />
      <Route element={token ? <AppLayout /> : <Navigate to="/login" replace state={{ requiereSesion: true }} />}>
        <Route index element={<HomePage />} />
        <Route path="representantes" element={<CatalogoPage key="representantes" recurso="representantes" />} />
        <Route path="estados-solicitud" element={<CatalogoPage key="estados-solicitud" recurso="estados-solicitud" />} />
        <Route path="solicitudes" element={<RequestsPage />} />
        <Route path="solicitudes/:solicitudId/tareas" element={<TasksPage />} />
        <Route path="solicitudes/:solicitudId/tareas/nueva" element={<TaskCreatePage />} />
        <Route path="solicitudes/:solicitudId/tareas/:id/editar" element={<TaskEditPage />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App
