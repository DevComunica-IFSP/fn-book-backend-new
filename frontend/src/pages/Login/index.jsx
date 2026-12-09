import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { Input } from '../../components'
import { authApi } from '../../services/api'
import './style.css'

export default function Login() {
  const navigate = useNavigate()
  const location = useLocation()
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setLoading(true)
    const form = new FormData(event.currentTarget)
    try {
      await authApi.login(String(form.get('email')).trim(), String(form.get('password')))
      navigate(location.state?.from || '/', { replace: true })
    } catch (requestError) {
      setError(requestError.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="main-container-auth">
      <div className="image">
        <div className="image-tittle">
          <h1>Fake News Book</h1>
          <p>menos FOFOCA, <span>mais FATOS</span></p>
        </div>
      </div>
      <div className="main-container-content">
        <div className="logotype"><Link to="/">FN Book</Link></div>
        <div className="main-container-section">
          <h1 style={{ marginTop: 0 }}>Login</h1>
          <p className="bem-vindo">Bem-vindo(a) de volta! Faça login para continuar</p>
          {location.state?.registered && <p role="status">Cadastro concluído. Entre com seu email e senha.</p>}
          <form className="formulario" onSubmit={handleSubmit}>
            <label htmlFor="email">Email</label>
            <Input inputType="email" inputId="email" inputName="email" inputPlaceholder="name@example.com" required autoComplete="email" />
            <label htmlFor="password">Senha</label>
            <Input inputType="password" inputId="password" inputName="password" inputPlaceholder="" required autoComplete="current-password" />
            {error && <p role="alert">{error}</p>}
            <button type="submit" className="buttonLogin" disabled={loading}>
              {loading ? 'Entrando...' : 'Entrar'}
            </button>
          </form>
          <p className="main-container-content-link">Não possui uma conta ainda? <Link to="/register">Crie uma gratuitamente</Link></p>
        </div>
      </div>
    </div>
  )
}
