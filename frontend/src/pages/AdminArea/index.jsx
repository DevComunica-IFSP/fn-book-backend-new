import { useCallback, useEffect, useState } from 'react'
import {
  apiRequest, categoryApi, commentApi, newsApi, originApi, reportApi,
  sourceApi, ufApi, userApi, similarNewsApi, notificationApi,
} from '../../services/api'

const pageStyle = { maxWidth: 1200, margin: '125px auto 60px', padding: '24px' }
const formStyle = { display: 'flex', flexWrap: 'wrap', gap: 10, margin: '12px 0' }

export default function AdminArea() {
  const [data, setData] = useState({ news: [], categories: [], ufs: [], users: [], origins: [], sources: [], reports: [], notifications: [], comments: [], similar: [] })
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const [loading, setLoading] = useState(true)

  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const [news, categories, ufs, users, origins, sources, reports, notifications, comments] = await Promise.all([
        newsApi.list(), categoryApi.list(), ufApi.list(), userApi.list(),
        originApi.list(), apiRequest('/api/ConsultedSources'), reportApi.list(), notificationApi.list(), commentApi.list(),
      ])
      const similar = (await Promise.all(news.map((item) => similarNewsApi.byNews(item.id))))
        .flat()
      setData({ news, categories, ufs, users, origins, sources, reports, notifications, comments, similar })
    } catch (requestError) {
      setError(requestError.message)
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => { load() }, [load])

  async function act(operation, successMessage) {
    setError('')
    setMessage('')
    try {
      await operation()
      setMessage(successMessage)
      await load()
    } catch (requestError) {
      setError(requestError.message)
    }
  }

  async function submit(event, operation, successMessage) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    event.currentTarget.reset()
    await act(() => operation(form), successMessage)
  }

  function NewsEditor() {
    return (
      <section>
        <h2>Notícias</h2>
        <form style={formStyle} onSubmit={(event) => submit(event, (form) => newsApi.create({
          title: String(form.get('title')).trim(),
          text: String(form.get('text')).trim(),
          image: String(form.get('image')).trim() || null,
          categoryId: String(form.get('categoryId')) || null,
        }), 'Notícia cadastrada.')}>
          <input name="title" placeholder="Título" required maxLength={500} />
          <input name="text" placeholder="Texto" required />
          <input name="image" type="url" placeholder="URL da imagem (opcional)" />
          <select name="categoryId" defaultValue=""><option value="">Sem categoria</option>
            {data.categories.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}
          </select>
          <button>Criar notícia</button>
        </form>
        {data.news.map((item) => (
          <article key={item.id} style={{ borderBottom: '1px solid #ddd', padding: '12px 0' }}>
            <strong>{item.title}</strong> · {item.views} visualizações · {item.isVerified ? (item.finalTruth ? 'Verificada: verdadeira' : 'Verificada: falsa') : 'Não verificada'}
            <div style={formStyle}>
              <button type="button" onClick={() => {
                const title = window.prompt('Novo título:', item.title)
                if (title == null) return
                const text = window.prompt('Novo texto:', item.text)
                if (text == null) return
                act(() => newsApi.update(item.id, {
                  title, text, image: item.image, categoryId: item.categoryId,
                  contentHash: item.contentHash, aiTruth: item.aiTruth,
                  justification: item.justification, aiModel: item.aiModel,
                  aiConfidence: item.aiConfidence, aiClassificationDate: item.aiClassificationDate,
                  embedding: item.embedding,
                }), 'Notícia atualizada.')
              }}>Editar texto</button>
              <button type="button" onClick={() => act(() => newsApi.verify(item.id, true), 'Verificação atualizada.')}>Marcar verdadeira</button>
              <button type="button" onClick={() => act(() => newsApi.verify(item.id, false), 'Verificação atualizada.')}>Marcar falsa</button>
              <button type="button" onClick={() => window.confirm('Excluir esta notícia?') && act(() => newsApi.remove(item.id), 'Notícia removida.')}>Excluir</button>
            </div>
          </article>
        ))}
      </section>
    )
  }

  function Taxonomy() {
    return (
      <>
        <section>
          <h2>Categorias</h2>
          <form style={formStyle} onSubmit={(event) => submit(event, (form) => categoryApi.create(String(form.get('name')).trim()), 'Categoria criada.')}>
            <input name="name" placeholder="Nova categoria" required /><button>Criar</button>
          </form>
          {data.categories.map((category) => <p key={category.id}>
            {category.name} <button type="button" onClick={() => {
              const name = window.prompt('Nome da categoria:', category.name)
              if (name?.trim()) act(() => categoryApi.update(category.id, name.trim()), 'Categoria atualizada.')
            }}>Editar</button> <button type="button" onClick={() => act(() => categoryApi.remove(category.id), 'Categoria removida.')}>Excluir</button>
          </p>)}
        </section>
        <section>
          <h2>Unidades federativas</h2>
          <form style={formStyle} onSubmit={(event) => submit(event, (form) => ufApi.create(String(form.get('sigla')).toUpperCase(), String(form.get('nome')).trim()), 'UF criada.')}>
            <input name="sigla" placeholder="Sigla" maxLength={2} required /><input name="nome" placeholder="Nome" required /><button>Criar</button>
          </form>
          {data.ufs.map((uf) => <p key={uf.ufId}>{uf.sigla} — {uf.nome}
            <button type="button" onClick={() => {
              const nome = window.prompt('Nome:', uf.nome)
              const sigla = window.prompt('Sigla:', uf.sigla)
              if (nome && sigla) act(() => ufApi.update(uf.ufId, sigla.toUpperCase(), nome.trim()), 'UF atualizada.')
            }}>Editar</button>
            <button type="button" onClick={() => act(() => ufApi.remove(uf.ufId), 'UF removida.')}>Excluir</button>
          </p>)}
        </section>
      </>
    )
  }

  function OriginsSources() {
    return (
      <>
        <section>
          <h2>Origens de notícia</h2>
          <form style={formStyle} onSubmit={(event) => submit(event, (form) => originApi.create({
            userId: String(form.get('userId')), newsId: String(form.get('newsId')),
            ufId: String(form.get('ufId')), date: new Date().toISOString(),
          }), 'Origem registrada.')}>
            <select name="newsId" required defaultValue=""><option value="">Notícia</option>{data.news.map((news) => <option key={news.id} value={news.id}>{news.title}</option>)}</select>
            <select name="userId" required defaultValue=""><option value="">Usuário associado</option>{data.users.map((user) => <option key={user.id} value={user.id}>{user.name}</option>)}</select>
            <select name="ufId" required defaultValue=""><option value="">UF</option>{data.ufs.map((uf) => <option key={uf.ufId} value={uf.ufId}>{uf.sigla}</option>)}</select>
            <button>Registrar origem</button>
          </form>
          {data.origins.map((origin) => <p key={origin.origemId}>{origin.newsId} · UF {origin.ufId} · {new Date(origin.date).toLocaleDateString('pt-BR')}
            <button type="button" onClick={() => {
              const date = window.prompt('Data/hora ISO:', origin.date)
              if (!date) return
              act(() => originApi.update(origin.origemId, {
                userId: origin.userId, newsId: origin.newsId, ufId: origin.ufId, date,
              }), 'Origem atualizada.')
            }}>Editar</button>
            <button type="button" onClick={() => act(() => originApi.remove(origin.origemId), 'Origem removida.')}>Excluir</button>
          </p>)}
        </section>
        <section>
          <h2>Fontes consultadas</h2>
          <form style={formStyle} onSubmit={(event) => submit(event, (form) => sourceApi.create({
            newsId: String(form.get('newsId')), url: String(form.get('url')).trim(), summary: String(form.get('summary')).trim(),
          }), 'Fonte cadastrada.')}>
            <select name="newsId" required defaultValue=""><option value="">Notícia</option>{data.news.map((news) => <option key={news.id} value={news.id}>{news.title}</option>)}</select>
            <input name="url" type="url" placeholder="URL" required /><input name="summary" placeholder="Resumo" required /><button>Adicionar fonte</button>
          </form>
          {data.sources.map((source) => <p key={source.id}><a href={source.url} target="_blank" rel="noreferrer">{source.url}</a> — {source.summary}
            <button type="button" onClick={() => {
              const url = window.prompt('URL da fonte:', source.url)
              const summary = window.prompt('Resumo:', source.summary)
              if (url && summary) act(() => sourceApi.update(source.id, {
                newsId: source.newsId, url, summary,
              }), 'Fonte atualizada.')
            }}>Editar</button>
            <button type="button" onClick={() => act(() => sourceApi.remove(source.id), 'Fonte removida.')}>Excluir</button>
          </p>)}
        </section>
        <section>
          <h2>Notícias relacionadas</h2>
          <form style={formStyle} onSubmit={(event) => submit(event, (form) => similarNewsApi.create({
            newsId: String(form.get('newsId')), similarNewsId: String(form.get('similarNewsId')),
            similarity: Number(form.get('similarity')),
          }), 'Relação criada.')}>
            <select name="newsId" required defaultValue=""><option value="">Notícia</option>{data.news.map((news) => <option key={news.id} value={news.id}>{news.title}</option>)}</select>
            <select name="similarNewsId" required defaultValue=""><option value="">Similar</option>{data.news.map((news) => <option key={news.id} value={news.id}>{news.title}</option>)}</select>
            <input name="similarity" type="number" min="0" max="1" step="0.01" defaultValue="0.5" required /><button>Relacionar</button>
          </form>
          {data.similar.map((relation) => <p key={`${relation.newsId}-${relation.similarNewsId}`}>
            {data.news.find((item) => item.id === relation.newsId)?.title || relation.newsId}
            {' → '}
            {data.news.find((item) => item.id === relation.similarNewsId)?.title || relation.similarNewsId}
            {' · '}{relation.similarity}
            <button type="button" onClick={() => {
              const similarity = window.prompt('Similaridade entre 0 e 1:', String(relation.similarity))
              if (similarity != null && Number(similarity) >= 0 && Number(similarity) <= 1) {
                act(() => similarNewsApi.update(relation.newsId, relation.similarNewsId, Number(similarity)), 'Relação atualizada.')
              }
            }}>Editar</button>
            <button type="button" onClick={() => act(() => similarNewsApi.remove(relation.newsId, relation.similarNewsId), 'Relação removida.')}>Excluir</button>
          </p>)}
        </section>
      </>
    )
  }

  function UsersReports() {
    return (
      <>
        <section>
          <h2>Usuários e permissões</h2>
          {data.users.map((user) => <p key={user.id}>{user.name} — {user.email} ({user.userType})
            <select aria-label={`Papel de ${user.name}`} value={user.userType} onChange={(event) => act(() => userApi.updateRole(user.id, event.target.value), 'Papel atualizado; a mudança passa a valer após novo login.')}>
              <option value="usuario">usuario</option><option value="admin">admin</option>
            </select>
            <button type="button" onClick={() => window.confirm(`Excluir ${user.name}?`) && act(() => userApi.remove(user.id), 'Usuário removido.')}>Excluir</button>
          </p>)}
        </section>
        <section>
          <h2>Denúncias de comentários</h2>
          {data.reports.length === 0 && <p>Nenhuma denúncia pendente.</p>}
          {data.reports.map((report) => <p key={report.id}>{report.reason} · comentário {report.commentId}
            <button type="button" onClick={() => {
              const reason = window.prompt('Atualizar motivo:', report.reason)
              if (reason?.trim()) act(() => reportApi.update(report.id, reason.trim()), 'Denúncia atualizada.')
            }}>Editar</button>
            <button type="button" onClick={() => act(() => reportApi.remove(report.id), 'Denúncia encerrada.')}>Encerrar denúncia</button>
          </p>)}
          <h3>Comentários recentes</h3>
          <p>As denúncias podem ser registradas junto ao comentário na página inicial.</p>
        </section>
        <section>
          <h2>Notificações</h2>
          <form style={formStyle} onSubmit={(event) => submit(event, (form) => notificationApi.create({
            userId: String(form.get('userId')), commentId: String(form.get('commentId')),
            type: String(form.get('type')).trim(), quantity: Number(form.get('quantity')),
            isRead: false,
          }), 'Notificação criada.')}>
            <select name="userId" required defaultValue=""><option value="">Usuário</option>{data.users.map((user) => <option key={user.id} value={user.id}>{user.name}</option>)}</select>
            <select name="commentId" required defaultValue=""><option value="">Comentário</option>{data.comments.map((comment) => <option key={comment.id} value={comment.id}>{comment.text.slice(0, 100)}</option>)}</select>
            <input name="type" placeholder="Tipo" maxLength={50} required /><input name="quantity" type="number" min="1" defaultValue="1" required />
            <button>Criar notificação</button>
          </form>
          {data.notifications.map((notification) => <p key={notification.id}>
            {notification.type} · usuário {notification.userId} · comentário {notification.commentId} · {notification.quantity}
            <button type="button" onClick={() => {
              const type = window.prompt('Tipo:', notification.type)
              const quantity = window.prompt('Quantidade:', String(notification.quantity))
              if (!type || !quantity || Number(quantity) < 1) return
              act(() => notificationApi.update(notification.id, {
                userId: notification.userId, commentId: notification.commentId, type, quantity: Number(quantity), isRead: notification.isRead,
              }), 'Notificação atualizada.')
            }}>Editar</button>
            <button type="button" onClick={() => act(() => notificationApi.remove(notification.id), 'Notificação removida.')}>Excluir</button>
          </p>)}
        </section>
      </>
    )
  }

  return (
    <main style={pageStyle}>
      <h1>Área administrativa</h1>
      <p>Operações protegidas pela autorização da API. A API valida a permissão em cada alteração.</p>
      {message && <p role="status">{message}</p>}
      {error && <p role="alert">{error}</p>}
      {loading ? <p>Carregando dados administrativos...</p> : (
        <>
          <NewsEditor />
          <Taxonomy />
          <OriginsSources />
          <UsersReports />
        </>
      )}
    </main>
  )
}
