import { useEffect, useState } from 'react'
import { NavLink } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import './style.css'

const ANALYTICS_DASHBOARD_URL = 'https://datastudio.google.com/reporting/7dba00af-1869-4d41-9c70-e78e131fff41'

export default function Navbar() {
  const [isMenuOpen, setIsMenuOpen] = useState(false)
  const [isScrolled, setIsScrolled] = useState(false)
  const { user, logout } = useAuth()

  useEffect(() => {
    const handleScroll = () => setIsScrolled(window.scrollY > 50)
    window.addEventListener('scroll', handleScroll)
    return () => window.removeEventListener('scroll', handleScroll)
  }, [])

  return (
    <>
      {isMenuOpen && <div className="menu-overlay" onClick={() => setIsMenuOpen(false)} />}
      <div className={`navbar ${isScrolled ? 'scrolled' : ''}`}>
        <NavLink className="logotype" to="/">FN Book</NavLink>
        <button className="menu-toggle" onClick={() => setIsMenuOpen((open) => !open)} aria-label="Abrir menu">☰</button>
        <div className={`links ${isMenuOpen ? 'open' : ''}`}>
          <NavLink to="/">Início</NavLink>
          <a href={ANALYTICS_DASHBOARD_URL} target="_blank" rel="noreferrer">Painel de análises</a>
          <NavLink to="/about">Sobre nós</NavLink>
          {user ? (
            <>
              <NavLink to="/profile">{user.name}</NavLink>
              {user.userType === 'admin' && <NavLink to="/admin-area">Administração</NavLink>}
              <button type="button" className="btn-login" onClick={logout}>Sair</button>
            </>
          ) : (
            <>
              <NavLink to="/login"><span className="btn-login">Entrar</span></NavLink>
              <NavLink to="/register"><span className="btn-register">Cadastre-se</span></NavLink>
            </>
          )}
        </div>
      </div>
    </>
  )
}
