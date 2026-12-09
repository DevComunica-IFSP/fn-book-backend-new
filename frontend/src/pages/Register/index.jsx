import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Input } from '../../components'
import { userApi } from '../../services/api'
import './style.css'

export default function Register() {
  const navigate = useNavigate()
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setLoading(true)
    const form = new FormData(event.currentTarget)
    const password = String(form.get('password'))
    if (password.length < 8 || password.length > 128 || !password.trim()) {
      setError('A senha deve ter de 8 a 128 caracteres e não pode conter apenas espaços.')
      setLoading(false)
      return
    }
    try {
      await userApi.register({
        name: String(form.get('name')).trim(),
        email: String(form.get('email')).trim(),
        password,
        profilePicture: String(form.get('profilePicture')).trim() || null,
        birthDate: String(form.get('birthDate')) || null,
      })
      navigate('/login', { replace: true, state: { registered: true } })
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
          <p>menos FOFOCAS, <span>mais FATOS</span></p>
        </div>
      </div>
      <div className="main-container-content">
        <div className="logotype"><Link to="/">FN Book</Link></div>
        <div className="main-container-section">
          <h1>Cadastro</h1>
          <p className="bem-vindo">Bem-vindo(a)! É um prazer ter você conosco</p>
          <form className="formulario" onSubmit={handleSubmit}>
            <label htmlFor="name">Nome completo</label>
            <Input inputType="text" inputId="name" inputName="name" inputPlaceholder="Mario dos Santos" maxLength={200} required autoComplete="name" />
            <label htmlFor="email">Email</label>
            <Input inputType="email" inputId="email" inputName="email" inputPlaceholder="name@example.com" maxLength={255} required autoComplete="email" />
            <label htmlFor="profilePicture">Foto de perfil (URL opcional)</label>
            <Input inputType="url" inputId="profilePicture" inputName="profilePicture" inputPlaceholder="https://..." maxLength={500} autoComplete="url" />
            <small>A imagem deve estar hospedada; o cadastro aceita um link, não upload de arquivo.</small>
            <label htmlFor="birthDate">Data de nascimento (opcional)</label>
            <Input inputType="date" inputId="birthDate" inputName="birthDate" max={new Date().toISOString().slice(0, 10)} />
            <label htmlFor="password">Senha</label>
            <Input inputType="password" inputId="password" inputName="password" inputPlaceholder="Mínimo de 8 caracteres" minLength={8} maxLength={128} required autoComplete="new-password" />
            {error && <p role="alert">{error}</p>}
            <button type="submit" className="buttonLogin" disabled={loading}>
              {loading ? 'Cadastrando...' : 'Criar conta'}
            </button>
          </form>
          <p className="main-container-content-link">Já possui uma conta? <Link to="/login">Faça login aqui</Link></p>
        </div>
      </div>
    </div>
  )
}
