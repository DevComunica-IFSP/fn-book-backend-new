/* eslint-disable react/prop-types */
import { Routes, Route, Navigate, Outlet, useLocation } from 'react-router-dom'
import { About, AdminArea, Home, Login, Register, Profile } from './pages'
import Navbar from './components/Navbar'
import { AuthProvider } from './auth/AuthContext'
import { useAuth } from './auth/useAuth'

function Layout() {
  return (
    <>
      <Navbar />
      <Outlet />
    </>
  )
}

function RequireAuth({ admin = false }) {
  const { session, isRestoring } = useAuth()
  const location = useLocation()
  if (isRestoring) return <p role="status">Validando sessão...</p>
  if (!session) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (admin && session.user?.userType !== 'admin') return <Navigate to="/" replace />
  return <Outlet />
}

export default function App() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route element={<Layout />}>
          <Route path="/" element={<Home />} />
          <Route path="/about" element={<About />} />
          <Route element={<RequireAuth />}>
            <Route path="/profile" element={<Profile />} />
          </Route>
          <Route element={<RequireAuth admin />}>
            <Route path="/admin-area" element={<AdminArea />} />
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </AuthProvider>
  )
}