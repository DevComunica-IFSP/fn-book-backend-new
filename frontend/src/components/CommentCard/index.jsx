/* eslint-disable react/prop-types */
import { useState } from 'react'
import LikeCount from '../LikeCount'
import './style.css'

export default function CommentCard({ comment, user, onLike, onReport, onEdit, onDelete }) {
  const [imageFailed, setImageFailed] = useState(false)
  const name = comment.author?.name || 'Usuário'
  const initials = name.trim().split(/\s+/).slice(0, 2).map((part) => part[0]).join('').toUpperCase()
  const date = new Date(comment.date)
  const formattedDate = Number.isNaN(date.getTime()) ? '' : date.toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' })
  const owns = user?.id?.toLowerCase() === comment.userId?.toLowerCase()
  const canEdit = owns || user?.userType === 'admin'

  return (
    <div className="comment-container">
      {comment.author?.profilePicture && !imageFailed
        ? <img src={comment.author.profilePicture} alt={`Foto de ${name}`} onError={() => setImageFailed(true)} />
        : <div className="comment-avatar-fallback" aria-hidden="true">{initials || '?'}</div>}
      <div className="comment-info-text">
        <p className="name">{name}</p>
        <p className="text">{comment.text}</p>
        <div className="comment-meta">
          {formattedDate && <div className="comment-meta__date-row">
            <time className="date" dateTime={comment.date}>{formattedDate}</time>
          </div>}
          <div className="comment-meta__main">
            {user ? <button className={`comment-action comment-action--like${comment.likedByUser ? ' is-active' : ''}`} type="button" onClick={onLike} aria-pressed={comment.likedByUser}>
              {comment.likedByUser ? 'Descurtir' : 'Curtir'} · {comment.likeCount ?? 0}
            </button> : <LikeCount count={comment.likeCount} />}
            {user && !owns && <button className="comment-action" type="button" onClick={onReport}>Denunciar</button>}
          </div>
          {canEdit && <div className="comment-meta__owner-actions">
            <button className="comment-action" type="button" onClick={onEdit}>Editar</button>
            <button className="comment-action comment-action--delete" type="button" onClick={onDelete}>Excluir</button>
          </div>}
        </div>
      </div>
    </div>
  )
}
