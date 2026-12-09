const API_BASE_URL = (
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000'
).replace(/\/+$/, '')
const SESSION_KEY = 'fnbook.session'

export class ApiError extends Error {
  constructor(message, status, retryAfter) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.retryAfter = retryAfter
  }
}

export function getSession() {
  try {
    const session = JSON.parse(sessionStorage.getItem(SESSION_KEY) || 'null')
    if (!session?.accessToken || !session?.expiresAtUtc ||
      new Date(session.expiresAtUtc).getTime() <= Date.now()) {
      sessionStorage.removeItem(SESSION_KEY)
      return null
    }
    return session
  } catch {
    sessionStorage.removeItem(SESSION_KEY)
    return null
  }
}

export function saveSession(session) {
  sessionStorage.setItem(SESSION_KEY, JSON.stringify(session))
  window.dispatchEvent(new Event('fnbook:session'))
}

export function replaceSession(session) {
  sessionStorage.setItem(SESSION_KEY, JSON.stringify(session))
}

export function clearSession() {
  sessionStorage.removeItem(SESSION_KEY)
  window.dispatchEvent(new Event('fnbook:session'))
}

export async function apiRequest(path, { method = 'GET', body, signal, headers = {} } = {}) {
  const session = getSession()
  const response = await fetch(`${API_BASE_URL}${path}`, {
    method,
    signal,
    headers: {
      ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      ...(session?.accessToken ? { Authorization: `Bearer ${session.accessToken}` } : {}),
      ...headers,
    },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }),
  })

  if (response.status === 204) return null

  const contentType = response.headers.get('content-type') || ''
  const payload = contentType.includes('json')
    ? await response.json().catch(() => null)
    : await response.text().catch(() => '')
  if (!response.ok) {
    if (response.status === 401 && session) clearSession()
    const message = payload?.error || payload?.title ||
      (typeof payload === 'string' && payload.trim()) ||
      (payload?.errors && Object.values(payload.errors).flat().join(' ')) ||
      `A API respondeu com HTTP ${response.status}.`
    throw new ApiError(message, response.status, response.headers.get('Retry-After'))
  }
  return payload
}

const get = (path, options = {}) => apiRequest(path, options)
const post = (path, body) => apiRequest(path, { method: 'POST', body })
const put = (path, body) => apiRequest(path, { method: 'PUT', body })
const patch = (path, body) => apiRequest(path, { method: 'PATCH', body })
const del = (path) => apiRequest(path, { method: 'DELETE' })
const id = (value) => encodeURIComponent(value)

export const authApi = {
  async login(email, password) {
    const result = await post('/api/Auth/login', { email, password })
    saveSession(result)
    return result
  },
  me: () => get('/api/Auth/me'),
}

export const userApi = {
  list: () => get('/api/Users'),
  get: (userId) => get(`/api/Users/${id(userId)}`),
  register: (body) => post('/api/Users', body),
  update: (userId, body) => put(`/api/Users/${id(userId)}`, body),
  updateRole: (userId, userType) => put(`/api/Users/${id(userId)}/role`, { userType }),
  remove: (userId) => del(`/api/Users/${id(userId)}`),
}

export const newsApi = {
  list: (signal) => get('/api/News', { signal }),
  get: (newsId) => get(`/api/News/${id(newsId)}`),
  create: (body) => post('/api/News', body),
  update: (newsId, body) => put(`/api/News/${id(newsId)}`, body),
  verify: (newsId, finalTruth) => put(`/api/News/${id(newsId)}/verification`, { finalTruth }),
  remove: (newsId) => del(`/api/News/${id(newsId)}`),
  registerView: (newsId) => post(`/api/News/${id(newsId)}/views`),
  registerShare: (newsId) => post(`/api/News/${id(newsId)}/shares`),
}

export const categoryApi = {
  list: (signal) => get('/api/Categories', { signal }),
  create: (name) => post('/api/Categories', { name }),
  update: (categoryId, name) => put(`/api/Categories/${id(categoryId)}`, { name }),
  remove: (categoryId) => del(`/api/Categories/${id(categoryId)}`),
}

export const ufApi = {
  list: (signal) => get('/api/Ufs', { signal }),
  create: (sigla, nome) => post('/api/Ufs', { sigla, nome }),
  update: (ufId, sigla, nome) => put(`/api/Ufs/${id(ufId)}`, { sigla, nome }),
  remove: (ufId) => del(`/api/Ufs/${id(ufId)}`),
}

export const commentApi = {
  list: (signal) => get('/api/Comments', { signal }),
  create: (newsId, text, parentCommentId = null) =>
    post('/api/Comments', { newsId, text, parentCommentId }),
  update: (commentId, text) => put(`/api/Comments/${id(commentId)}`, { text }),
  remove: (commentId) => del(`/api/Comments/${id(commentId)}`),
  report: (commentId, reason) => post('/api/CommentReports', { commentId, reason }),
}

export const likeApi = {
  newsByNews: (newsId) => get(`/api/news-likes/noticia/${id(newsId)}`),
  commentsByComment: (commentId) => get(`/api/comment-likes/comentario/${id(commentId)}`),
  news: (newsId, userId) => post('/api/news-likes', { newsId })
    .catch(async (error) => {
      if (error.status !== 409) throw error
      await del(`/api/news-likes/${id(newsId)}/${id(userId)}`)
      return null
    }),
  unlikeNews: (newsId, userId) => del(`/api/news-likes/${id(newsId)}/${id(userId)}`),
  comment: (commentId, userId) => post('/api/comment-likes', { commentId })
    .catch(async (error) => {
      if (error.status !== 409) throw error
      await del(`/api/comment-likes/${id(commentId)}/${id(userId)}`)
      return null
    }),
  unlikeComment: (commentId, userId) => del(`/api/comment-likes/${id(commentId)}/${id(userId)}`),
}

export const originApi = {
  list: (signal) => get('/api/NewsOrigins', { signal }),
  byNews: (newsId) => get(`/api/NewsOrigins/by-news/${id(newsId)}`),
  create: (body) => post('/api/NewsOrigins', body),
  update: (originId, body) => put(`/api/NewsOrigins/${id(originId)}`, body),
  remove: (originId) => del(`/api/NewsOrigins/${id(originId)}`),
}
export const sourceApi = {
  byNews: (newsId) => get(`/api/ConsultedSources/by-news/${id(newsId)}`),
  create: (body) => post('/api/ConsultedSources', body),
  update: (sourceId, body) => put(`/api/ConsultedSources/${id(sourceId)}`, body),
  remove: (sourceId) => del(`/api/ConsultedSources/${id(sourceId)}`),
}
export const similarNewsApi = {
  byNews: (newsId) => get(`/api/SimilarNews/by-news/${id(newsId)}`),
  create: (body) => post('/api/SimilarNews', body),
  update: (newsId, similarNewsId, similarity) =>
    put(`/api/SimilarNews/${id(newsId)}/${id(similarNewsId)}`, { similarity }),
  remove: (newsId, similarNewsId) => del(`/api/SimilarNews/${id(newsId)}/${id(similarNewsId)}`),
}
export const notificationApi = {
  list: () => get('/api/Notifications'),
  byUser: (userId) => get(`/api/Notifications/by-user/${id(userId)}`),
  create: (body) => post('/api/Notifications', body),
  update: (notificationId, body) => put(`/api/Notifications/${id(notificationId)}`, body),
  remove: (notificationId) => del(`/api/Notifications/${id(notificationId)}`),
  markRead: (notificationId) => patch(`/api/Notifications/${id(notificationId)}/read`, {}),
  markAllRead: (userId) => patch(`/api/Notifications/by-user/${id(userId)}/read`, {}),
}
export const reportApi = {
  list: () => get('/api/CommentReports'),
  update: (reportId, reason) => put(`/api/CommentReports/${id(reportId)}`, { reason }),
  remove: (reportId) => del(`/api/CommentReports/${id(reportId)}`),
}

export async function getLikeCounts(newsIds, commentIds, signal) {
  if (!newsIds.length && !commentIds.length) return { newsCounts: [], commentCounts: [] }
  const query = new URLSearchParams()
  newsIds.forEach((value) => query.append('newsIds', value))
  commentIds.forEach((value) => query.append('commentIds', value))
  const result = await get(`/api/like-counts?${query}`, { signal })
  if (!Array.isArray(result.newsCounts) || !Array.isArray(result.commentCounts) ||
    result.newsCounts.length !== newsIds.length || result.commentCounts.length !== commentIds.length ||
    !result.newsCounts.every(Number.isInteger) || !result.commentCounts.every(Number.isInteger)) {
    throw new Error('A API retornou contagens de curtidas inválidas.')
  }
  return result
}

export async function getHomeNews(signal) {
  const [news, categories] = await Promise.all([
    newsApi.list(signal),
    categoryApi.list(signal),
  ])
  const likeCounts = await getLikeCounts(news.map((item) => item.id), [], signal)
  const categoryNames = new Map(categories.map((category) => [category.id.toLowerCase(), category.name]))
  return news.map((item, index) => ({
    ...item,
    topic: item.categoryId ? categoryNames.get(item.categoryId.toLowerCase()) || 'Categoria' : 'Sem categoria',
    flag: item.isVerified ? item.finalTruth : null,
    likeCount: likeCounts.newsCounts[index] ?? 0,
  })).sort((a, b) => b.views - a.views)
}

export async function getCommentsForNews(newsId, signal) {
  const comments = await commentApi.list(signal)
  const relevant = comments
    .filter((comment) => comment.newsId?.toLowerCase() === newsId.toLowerCase())
    .sort((a, b) => new Date(a.date) - new Date(b.date))
  const counts = await getLikeCounts([], relevant.map((comment) => comment.id), signal)
  return relevant.map((comment, index) => ({
    ...comment,
    likeCount: counts.commentCounts[index] ?? 0,
  }))
}

export const getApiBaseUrl = () => API_BASE_URL
