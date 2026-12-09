import { useEffect, useState } from 'react'
import { Header, Carousel, Flag, MapWithClusters, Footer } from '../../components'
import ModalViewAllNews from '../../components/ModalViewAllNews'
import LikeCount from '../../components/LikeCount'
import { getHomeNews, getSession, newsApi } from '../../services/api'
import './style.css'

export default function Home() {
  const [news, setNews] = useState([])
  const [newsLoading, setNewsLoading] = useState(true)
  const [newsError, setNewsError] = useState('')
  const [viewsError, setViewsError] = useState(null)

  useEffect(() => {
    const controller = new AbortController()

    getHomeNews(controller.signal)
      .then(setNews)
      .catch((error) => {
        if (!controller.signal.aborted) {
          setNewsError(error.message)
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setNewsLoading(false)
        }
      })

    return () => controller.abort()
  }, [])

  const [modalOpen, setModalOpen] = useState(false)
  const [selectedCardData, setSelectedCardData] = useState(null)

  const updateNewsViews = (newsId, views) => {
    setNews((current) =>
      current
        .map((item) => item.id === newsId ? { ...item, views } : item)
        .sort((a, b) => b.views - a.views)
    )
    setSelectedCardData((current) =>
      current?.id === newsId ? { ...current, views } : current
    )
  }

  const viewAllInformations = (cardData) => {
    setSelectedCardData(cardData)
    setViewsError(null)
    setModalOpen(true)
    if (!getSession()) return
    newsApi.registerView(cardData.id)
      .then((views) => updateNewsViews(cardData.id, views))
      .catch((error) => setViewsError({ id: cardData.id, message: error.message }))
  }

  const truncateText = (text, maxChars) => {
    return text.length > maxChars ? text.substring(0, maxChars) + "..." : text
  }

  const spotlightNews = news.slice(0, 3)

  return (
    <div className="main-container">
      <Header />
      <div className="maps">
        <div className="map-container">
          <h1>Mapa de compartilhamento</h1>
          <p>Veja onde se concentra a maior incidência de Fake News</p>
          <MapWithClusters />
        </div>
        <div className="spotlight">
          <p style={{ marginBottom: '-30px' }}>Manchetes mais acessadas no momento</p>
          {newsLoading && <p>Carregando notícias...</p>}
          {!newsLoading && newsError && <p role="alert">{newsError}</p>}
          {!newsLoading && !newsError && spotlightNews.length === 0 && (
            <p>A API ainda não retornou notícias.</p>
          )}
          {!newsLoading && !newsError && spotlightNews.map((item, index) => (
            <div
              className="spotlight-content"
              onClick={() => viewAllInformations(item)}
              key={item.id}
            >
              <Flag truth={item.flag} />
              <h1 className="mini-card-title">{`#${index + 1} - ${item.title}`}</h1>
              <p className="mini-card-text">{truncateText(item.text, 130)}</p>
              <LikeCount count={item.likeCount} />
            </div>
          ))}
        </div>
      </div>
      {!newsLoading && !newsError && <Carousel news={news} onViewRecorded={updateNewsViews} />}
      <hr />
      <div className="faq">
        <div className="faq-content">
          <h1 className="title-faq">Perguntas <span>Frequentes</span></h1>
          <p className="subtitle-faq">Como cidadão, quero saber como contatar o chatbot pelo Telegram</p>
          <p className="faq-answer">Para contatar o nosso chatbot pelo Telegram, basta enviar uma mensagem
            para o bot, que pode ser acessado pelo <strong><a href="https://t.me/fake_news_analyzer_ifsp_hto_bot">clicando aqui</a></strong>. Nosso
            chatbot está disponível 24 horas por dia para responder suas dúvidas e fornecer informações
            atualizadas</p>
          <p className="subtitle-faq">Como cidadão, quero saber como colaborar na identificação de fake news</p>
          <p className="faq-answer">Você pode colaborar na identificação de fake news enviando notícias suspeitas
            ou links diretamente para o nosso chatbot, ele possui suporte para imagens, vídeos e texto.</p>
        </div>
      </div>
      <Footer/>

      {modalOpen && (
        <div className="modal-view-information">
          <ModalViewAllNews
            data={selectedCardData}
            viewsError={viewsError?.id === selectedCardData?.id ? viewsError.message : ''}
            onClose={() => setModalOpen(false)}
          />
        </div>
      )}
    </div>
  )
}