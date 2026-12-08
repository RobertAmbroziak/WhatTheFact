import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { UserProvider } from './game/UserContext'
import { useSpatialNavigation } from './game/useSpatialNavigation'
import { HomePage } from './pages/HomePage'
import { HostPage } from './pages/HostPage'
import { JoinPage } from './pages/JoinPage'

export default function App() {
  useSpatialNavigation()
  return (
    <UserProvider>
      {/* Synthwave backdrop: striped sun and a perspective grid, behind every screen. */}
      <div className="backdrop" aria-hidden>
        <div className="backdrop__sun" />
        <div className="backdrop__grid" />
      </div>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/host/:code?" element={<HostPage />} />
          <Route path="/join/:code?" element={<JoinPage />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </UserProvider>
  )
}
