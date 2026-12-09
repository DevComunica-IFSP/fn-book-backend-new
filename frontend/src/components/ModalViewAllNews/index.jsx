/* eslint-disable react/prop-types */
import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { PiShareNetwork } from 'react-icons/pi'
import { VscChromeClose } from 'react-icons/vsc'
import { SlEye } from 'react-icons/sl'
import { useAuth } from '../../auth/useAuth'
import { apiRequest, commentApi, getCommentsForNews, getLikeCounts, likeApi, newsApi, originApi, similarNewsApi, sourceApi, ufApi } from '../../services/api'
import Flag from '../Flag'
import CommentCard from '../CommentCard'
import LikeCount from '../LikeCount'
import './style.css'

export default function ModalViewAllNews({ data, onClose, viewsError = '' }) {
  const { user } = useAuth()
  const [comments, setComments] = useState([])
  const [commentsLoading, setCommentsLoading] = useState(true)
  const [commentsError, setCommentsError] = useState('')
  const [mutationError, setMutationError] = useState('')
  const [commentText, setCommentText] = useState('')
  const [newsLikeCount, setNewsLikeCount] = useState(data.likeCount ?? 0)
  const [newsLiked, setNewsLiked] = useState(false)
  const [shares, setShares] = useState(data.shares)
  const [shareLoading, setShareLoading] = useState(false)
  const [shareError, setShareError] = useState('')
  const [sources, setSources] = useState([])
  const [similar, setSimilar] = useState([])
  const [origins, setOrigins] = useState([])
  const [ufs, setUfs] = useState([])

  useEffect(() => {
    let active = true
    setCommentsLoading(true)
    setCommentsError('')
    getCommentsForNews(data.id)
      .then(async (items) => {
        if (!user) return items
        const likes = await Promise.all(items.map((item) => likeApi.commentsByComment(item.id).catch(() => [])))
        return items.map((item, index) => ({
          ...item,
          likedByUser: likes[index].some((like) => like.userId === user.id),
        }))
      })
      .then((items) => { if (active) setComments(items) })
      .catch((error) => { if (active) setCommentsError(error.message) })
      .finally(() => { if (active) setCommentsLoading(false) })
    return () => { active = false }
  }, [data.id, user])

  useEffect(() => {
    setNewsLikeCount(data.likeCount ?? 0)
    setNewsLiked(false)
    setShares(data.shares)
    setShareError('')
  }, [data.id, data.likeCount, data.shares])

  useEffect(() => {
    let active = true
    Promise.all([
      sourceApi.byNews(data.id),
      similarNewsApi.byNews(data.id),
      ufApi.list(),
      user ? originApi.byNews(data.id).catch(() => []) : Promise.resolve([]),
      user ? likeApi.newsByNews(data.id).catch(() => []) : Promise.resolve([]),
    ]).then(([newsSources, similarRows, ufRows, newsOrigins, likes]) => {
      if (!active) return
      setSources(newsSources)
      setSimilar(similarRows)
      setUfs(ufRows)
      setOrigins(newsOrigins)
      if (user) setNewsLiked(likes.some((like) => like.userId === user.id))
    }).catch((error) => { if (active) setMutationError(error.message) })
    return () => { active = false }
  }, [data.id, user])

  async function refreshComments() {
    const items = await getCommentsForNews(data.id)
    setComments(items)
  }

  async function submitComment(event) {
    event.preventDefault()
    setMutationError('')
    try {
      await commentApi.create(data.id, commentText.trim())
      setCommentText('')
      await refreshComments()
    } catch (error) { setMutationError(error.message) }
  }

  async function toggleNewsLike() {
    if (!user) return
    setMutationError('')
    try {
      if (newsLiked) await likeApi.unlikeNews(data.id, user.id)
      else await apiRequest('/api/news-likes', { method: 'POST', body: { newsId: data.id } })
      setNewsLiked(!newsLiked)
      setNewsLikeCount((await getLikeCounts([data.id], [])).newsCounts[0] ?? 0)
    } catch (error) { setMutationError(error.message) }
  }

  async function toggleCommentLike(comment) {
    if (!user) return
    try {
      const path = comment.likedByUser
        ? `/api/comment-likes/${comment.id}/${user.id}`
        : '/api/comment-likes'
      await apiRequest(path, {
        method: comment.likedByUser ? 'DELETE' : 'POST',
        ...(comment.likedByUser ? {} : { body: { commentId: comment.id } }),
      })
      const [likes, counts] = await Promise.all([
        likeApi.commentsByComment(comment.id),
        getLikeCounts([], [comment.id]),
      ])
      setComments((items) => items.map((item) => item.id === comment.id ? {
        ...item,
        likedByUser: likes.some((like) => like.userId === user.id),
        likeCount: counts.commentCounts[0] ?? 0,
      } : item))
    } catch (error) { setMutationError(error.message) }
  }

  function handleShare() {
    if (shareLoading) return
    const truth = data.flag == null ? 'AINDA NÃO VERIFICADA' : data.flag ? 'VERDADE' : 'MENTIRA'
    const url = window.location.origin
    const text = `Confira esta matéria no FN Book: ${data.title}. Resultado da verificação: ${truth}. ${url}`
    window.open(`https://api.whatsapp.com/send?text=${encodeURIComponent(text)}`, '_blank', 'noopener,noreferrer')
    if (!user) return
    setShareError('')
    setShareLoading(true)
    newsApi.registerShare(data.id)
      .then((count) => {
        if (!Number.isInteger(count) || count < 0) throw new Error('A API retornou uma contagem de compartilhamentos inválida.')
        setShares(count)
      })
      .catch((error) => setShareError(error.message))
      .finally(() => setShareLoading(false))
  }

  const ufNames = new Map(ufs.map((uf) => [uf.ufId.toLowerCase(), `${uf.sigla} — ${uf.nome}`]))

  return (
    <div className="modal-view-information">
      <div className="modal-view-information-content">
        <button onClick={onClose} className="btn-close" aria-label="Fechar"><VscChromeClose /></button>
        <div className="content">
          {data.image && <img className="img" src={data.image} alt="" />}
          <h1 className="content-title">{data.title}</h1>
          <p className="content-text">{data.text}</p>
          <div className="infos">
            <div className="views"><SlEye size={24} /><p>{data.views}</p></div>
            {user
              ? <button className={`btn-like${newsLiked ? ' is-active' : ''}`} type="button" onClick={toggleNewsLike} aria-pressed={newsLiked}>{newsLiked ? 'Descurtir' : 'Curtir'} · {newsLikeCount}</button>
              : <LikeCount count={newsLikeCount} />}
            <button type="button" className="btn-share" onClick={handleShare} aria-label="Compartilhar notícia" disabled={shareLoading}><PiShareNetwork size={24} /></button>
            {Number.isInteger(shares) && shares >= 0 && <span aria-label={`${shares} ações de compartilhamento`}>Compartilhamentos: {shares}</span>}
            <Flag truth={data.flag} />
          </div>
          {shareError && <p role="alert">{shareError}</p>}
          {shareLoading && <p role="status">Registrando ação de compartilhamento...</p>}
          {!data.isVerified && <p>Esta notícia ainda não foi verificada pela equipe.</p>}
          {(data.aiTruth !== null && data.aiTruth !== undefined) ||
          data.aiModel || data.aiConfidence !== null && data.aiConfidence !== undefined ||
          data.aiClassificationDate || data.justification ? (
            <section aria-label="Classificação automatizada">
              <h2>Classificação automatizada (IA)</h2>
              <p>Este resultado automático é distinto da verificação editorial.</p>
              {data.aiTruth !== null && data.aiTruth !== undefined &&
                <p>Resultado: {data.aiTruth ? 'Verdadeiro' : 'Falso'}</p>}
              {data.aiModel && <p>Modelo: {data.aiModel}</p>}
              {data.aiConfidence !== null && data.aiConfidence !== undefined &&
                <p>Confiança: {(data.aiConfidence * 100).toLocaleString('pt-BR', { maximumFractionDigits: 2 })}%</p>}
              {data.aiClassificationDate && <p>Classificado em: {new Date(data.aiClassificationDate).toLocaleString('pt-BR')}</p>}
              {data.justification && <p>Justificativa: {data.justification}</p>}
            </section>
          ) : null}
          {viewsError && <p role="alert">{viewsError}</p>}
          {origins.length > 0 && <section><h2>Origens registradas</h2>
            {origins.map((origin) => <p key={origin.origemId}>{ufNames.get(origin.ufId.toLowerCase()) || 'UF'} · {new Date(origin.date).toLocaleDateString('pt-BR')}</p>)}
          </section>}
          {sources.length > 0 && <section><h2>Fontes consultadas</h2>{sources.map((source) =>
            <article key={source.id}><a href={source.url} target="_blank" rel="noreferrer">{source.url}</a><p>{source.summary}</p></article>
          )}</section>}
          {similar.length > 0 && <section><h2>Notícias relacionadas</h2>{similar.map((relation) =>
            <SimilarNews key={relation.similarNewsId} id={relation.similarNewsId} score={relation.similarity} />
          )}</section>}
        </div>
        <hr />
        <div className="comments">
          <h1>Comentários</h1>
          <div className="comments-content" aria-live="polite">
            {commentsLoading && <p>Carregando comentários...</p>}
            {!commentsLoading && commentsError && <p role="alert">{commentsError}</p>}
            {!commentsLoading && !commentsError && comments.length === 0 && <p>Esta notícia ainda não tem comentários.</p>}
            {!commentsLoading && !commentsError && comments.map((comment) => (
              <CommentCard key={comment.id} comment={comment} user={user}
                onLike={() => toggleCommentLike(comment)}
                onReport={async () => {
                  const reason = window.prompt('Motivo da denúncia:')
                  if (reason?.trim()) try { await commentApi.report(comment.id, reason.trim()); setMutationError('Denúncia enviada.') }
                  catch (error) { setMutationError(error.message) }
                }}
                onEdit={async () => {
                  const text = window.prompt('Editar comentário:', comment.text)
                  if (text?.trim()) try { await commentApi.update(comment.id, text.trim()); setComments((items) => items.map((item) => item.id === comment.id ? { ...item, text: text.trim() } : item)) }
                  catch (error) { setMutationError(error.message) }
                }}
                onDelete={async () => {
                  if (!window.confirm('Excluir comentário?')) return
                  try { await commentApi.remove(comment.id); setComments((items) => items.filter((item) => item.id !== comment.id)) }
                  catch (error) { setMutationError(error.message) }
                }}
              />
            ))}
          </div>
          {mutationError && <p role="alert">{mutationError}</p>}
          {user ? <form className="comment-form" onSubmit={submitComment}>
            <label htmlFor="new-comment">Escreva um comentário</label>
            <textarea id="new-comment" value={commentText} onChange={(event) => setCommentText(event.target.value)} required maxLength={5000} />
            <button className="comment-submit" type="submit" disabled={!commentText.trim()}>Publicar comentário</button>
          </form> : <p className="comments-auth-note">Para comentar e curtir, <Link to="/login">entre na sua conta</Link>.</p>}
        </div>
      </div>
    </div>
  )
}

function SimilarNews({ id, score }) {
  const [item, setItem] = useState(null)
  useEffect(() => {
    let active = true
    newsApi.get(id).then((value) => { if (active) setItem(value) }).catch(() => {})
    return () => { active = false }
  }, [id])
  return <article><p>{item?.title || `Notícia ${id}`} · similaridade {Math.round(score * 100)}%</p><p>{item?.text?.slice(0, 180)}</p></article>
}
