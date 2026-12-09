import { useCallback, useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import { userApi, notificationApi, clearSession, newsApi, categoryApi } from '../../services/api'
import './style.css'

const NOTIFICATION_LABELS = {
  resposta: ['Respondeu ao seu comentário', 'Responderam ao seu comentário'],
  curtida: ['Curtiu seu comentário', 'Curtiram seu comentário'],
}

function notificationLabel({ type, quantity }) {
  const labels = NOTIFICATION_LABELS[type]
  if (!labels) return `${type} · ${quantity}`
  return quantity > 1 ? `${quantity} pessoas — ${labels[1]}` : labels[0]
}

export default function Profile() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [avatarFailed, setAvatarFailed] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const [notifications, setNotifications] = useState(null)
  const [notificationsError, setNotificationsError] = useState('')
  const [myNews, setMyNews] = useState([])
  const [categories, setCategories] = useState([])
  const [newsError, setNewsError] = useState('')

  const loadMyNews = useCallback(async () => {
    try {
      const [allNews, categoryRows] = await Promise.all([newsApi.list(), categoryApi.list()])
      setMyNews(allNews.filter((item) => item.createdBy?.toLowerCase() === user.id.toLowerCase()))
      setCategories(categoryRows)
      setNewsError('')
    } catch (requestError) { setNewsError(requestError.message) }
  }, [user.id])

  useEffect(() => { loadMyNews() }, [loadMyNews])

  async function submit(event) {
    event.preventDefault()
    setLoading(true)
    setError('')
    setMessage('')
    const form = new FormData(event.currentTarget)
    try {
      await userApi.update(user.id, {
        name: String(form.get('name')).trim(),
        email: String(form.get('email')).trim(),
        profilePicture: String(form.get('profilePicture')).trim() || null,
        birthDate: String(form.get('birthDate')) || null,
        stateId: user.stateId ?? null,
      })
      setMessage('Perfil atualizado. Saia e entre novamente para atualizar os dados da sessão.')
    } catch (requestError) {
      setError(requestError.message)
    } finally {
      setLoading(false)
    }
  }

  const loadNotifications = useCallback(async () => {
    try {
      setNotifications(await notificationApi.byUser(user.id))
      setNotificationsError('')
    } catch (requestError) {
      setNotificationsError(requestError.message)
    }
  }, [user.id])

  useEffect(() => { loadNotifications() }, [loadNotifications])

  async function markAllNotificationsRead() {
    try {
      await notificationApi.markAllRead(user.id)
      setNotifications((items) => items?.map((item) => ({ ...item, isRead: true })))
      setNotificationsError('')
    } catch (requestError) {
      setNotificationsError(requestError.message)
    }
  }

  const unreadCount = notifications?.filter((item) => !item.isRead).length ?? 0

  async function removeAccount() {
    if (!window.confirm('Excluir sua conta permanentemente? Esta ação não pode ser desfeita.')) return
    try {
      await userApi.remove(user.id)
      clearSession()
      navigate('/', { replace: true })
    } catch (requestError) {
      setError(requestError.message)
    }
  }

  async function createNews(event) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setNewsError('')
    try {
      await newsApi.create({
        title: String(form.get('title')).trim(),
        text: String(form.get('text')).trim(),
        image: String(form.get('image')).trim() || null,
        categoryId: String(form.get('categoryId')) || null,
      })
      event.currentTarget.reset()
      await loadMyNews()
    } catch (requestError) { setNewsError(requestError.message) }
  }

  const avatarInitial = user.name?.trim().charAt(0).toUpperCase() || '?'

  return (
    <main className="profile-page">
      <header className="profile-page__heading">
        <p className="profile-page__eyebrow">ÁREA DO USUÁRIO</p>
        <h1>Meu perfil</h1>
        <p>Gerencie seus dados, publicações e notificações em um só lugar.</p>
      </header>

      <section className="profile-overview" aria-label="Resumo da conta">
        <div className="profile-overview__identity">
          <div className="profile-avatar">
            {user.profilePicture && !avatarFailed
              ? <img src={user.profilePicture} alt="" onError={() => setAvatarFailed(true)} />
              : <span>{avatarInitial}</span>}
          </div>
          <div>
            <p className="profile-overview__eyebrow">SUA CONTA FN BOOK</p>
            <h2>{user.name}</h2>
            <p className="profile-overview__email">{user.email}</p>
          </div>
        </div>
        <span className="profile-overview__badge">Membro</span>
      </section>

      {message && <p className="profile-feedback profile-feedback--success" role="status">{message}</p>}
      {error && <p className="profile-feedback profile-feedback--error" role="alert">{error}</p>}

      <section className="profile-card">
        <div className="profile-card__heading">
          <p className="profile-card__eyebrow">DADOS DA CONTA</p>
          <h2>Informações pessoais</h2>
          <p>Mantenha seus dados de contato e perfil atualizados.</p>
        </div>
        <form onSubmit={submit} className="profile-form">
          <div className="profile-form__grid">
            <label className="profile-field" htmlFor="profile-name">Nome completo
              <input id="profile-name" name="name" defaultValue={user.name} maxLength={200} autoComplete="name" required />
            </label>
            <label className="profile-field" htmlFor="profile-email">Email
              <input id="profile-email" name="email" type="email" defaultValue={user.email} maxLength={255} autoComplete="email" required />
            </label>
            <label className="profile-field" htmlFor="profile-picture">Foto do perfil (URL)
              <input id="profile-picture" name="profilePicture" type="url" defaultValue={user.profilePicture || ''} maxLength={500} placeholder="https://..." autoComplete="url" />
            </label>
            <label className="profile-field" htmlFor="profile-birth-date">Data de nascimento
              <input id="profile-birth-date" name="birthDate" type="date" defaultValue={user.birthDate?.slice(0, 10) || ''} max={new Date().toISOString().slice(0, 10)} />
            </label>
          </div>
          <div className="profile-form__actions">
            <button className="profile-button" type="submit" disabled={loading}>{loading ? 'Salvando...' : 'Salvar alterações'}</button>
          </div>
        </form>
      </section>

      <section className="profile-card">
        <div className="profile-card__heading">
          <p className="profile-card__eyebrow">CONTRIBUIÇÕES</p>
          <h2>Minhas notícias</h2>
          <p>Publique e acompanhe as notícias que você compartilhou.</p>
        </div>
        <form onSubmit={createNews} className="profile-form">
          <div className="profile-form__grid">
            <label className="profile-field profile-field--full" htmlFor="news-title">Título
              <input id="news-title" name="title" required maxLength={500} />
            </label>
            <label className="profile-field profile-field--full" htmlFor="news-text">Texto
              <textarea id="news-text" name="text" required rows={5} />
            </label>
            <label className="profile-field" htmlFor="news-image">Imagem (URL)
              <input id="news-image" name="image" type="url" placeholder="https://..." />
            </label>
            <label className="profile-field" htmlFor="news-category">Categoria
              <select id="news-category" name="categoryId" defaultValue="">
                <option value="">Sem categoria</option>
                {categories.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}
              </select>
            </label>
          </div>
          <div className="profile-form__actions">
            <button className="profile-button" type="submit">Publicar notícia</button>
          </div>
        </form>
        {newsError && <p className="profile-feedback profile-feedback--error" role="alert">{newsError}</p>}
        {!myNews.length && <p className="profile-empty">Você ainda não publicou notícias.</p>}
        <div className="profile-news-list">
          {myNews.map((item) => <article key={item.id} className="profile-news">
            <div className="profile-news__details">
              <h3>{item.title}</h3>
              <p className={`profile-news__status${item.isVerified ? ' profile-news__status--verified' : ''}`}>
                {item.isVerified ? `Verificada: ${item.finalTruth ? 'verdadeira' : 'falsa'}` : 'Aguardando verificação'}
              </p>
            </div>
            <div className="profile-news__actions">
              <button className="profile-button profile-button--secondary" type="button" onClick={async () => {
                const title = window.prompt('Título:', item.title)
                const text = window.prompt('Texto:', item.text)
                if (title == null || text == null) return
                try {
                  await newsApi.update(item.id, {
                    title, text, image: item.image, categoryId: item.categoryId,
                    contentHash: item.contentHash, aiTruth: item.aiTruth, justification: item.justification,
                    aiModel: item.aiModel, aiConfidence: item.aiConfidence,
                    aiClassificationDate: item.aiClassificationDate, embedding: item.embedding,
                  })
                  await loadMyNews()
                } catch (requestError) { setNewsError(requestError.message) }
              }}>Editar</button>
              <button className="profile-button profile-button--danger" type="button" onClick={async () => {
                if (!window.confirm('Excluir esta notícia?')) return
                try { await newsApi.remove(item.id); await loadMyNews() }
                catch (requestError) { setNewsError(requestError.message) }
              }}>Excluir</button>
            </div>
          </article>)}
        </div>
      </section>

      <section className="profile-card">
        <div className="profile-card__heading">
          <p className="profile-card__eyebrow">ATIVIDADE</p>
          <h2>Notificações</h2>
          <p>Acompanhe as atualizações relacionadas à sua conta.</p>
        </div>
        <button className="profile-button profile-button--secondary" type="button" onClick={loadNotifications}>Atualizar notificações</button>
        {unreadCount > 0 && <button className="profile-button profile-button--secondary" type="button" onClick={markAllNotificationsRead}>Marcar todas como lidas ({unreadCount})</button>}
        {notifications === null && !notificationsError && <p className="profile-empty">Carregando notificações...</p>}
        {notificationsError && <p className="profile-feedback profile-feedback--error" role="alert">{notificationsError}</p>}
        {notifications?.length === 0 && <p className="profile-empty">Nenhuma notificação.</p>}
        <div className="profile-news-list">
          {notifications?.map((notification) => (
            <article key={notification.id} className="profile-notification">
              <div>
                <h3>{notificationLabel(notification)}</h3>
                <p className={`profile-news__status${notification.isRead ? '' : ' profile-news__status--unread'}`}>
                  {notification.isRead ? 'Lida' : 'Não lida'}
                </p>
              </div>
              {!notification.isRead && <button className="profile-button profile-button--secondary" type="button" onClick={async () => {
                try {
                  await notificationApi.markRead(notification.id)
                  setNotifications((items) => items.map((item) => item.id === notification.id ? { ...item, isRead: true } : item))
                } catch (requestError) { setNotificationsError(requestError.message) }
              }}>Marcar como lida</button>}
            </article>
          ))}
        </div>
      </section>

      <section className="profile-card profile-card--danger">
        <div>
          <h2>Excluir conta</h2>
          <p>Esta ação é permanente e remove sua conta do FN Book.</p>
        </div>
        <button className="profile-button profile-button--danger" type="button" onClick={removeAccount}>Excluir minha conta</button>
      </section>
    </main>
  )
}
