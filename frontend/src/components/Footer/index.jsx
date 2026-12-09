import { useState } from 'react'
import { Link } from 'react-router-dom'
import './style.css'

export default function Footer() {
  const [showNewsletterNotice, setShowNewsletterNotice] = useState(false)

  function handleNewsletterSubmit(event) {
    event.preventDefault()
    setShowNewsletterNotice(true)
  }

  return (
    <footer className="footer">
      <div className="footer-content">
        <div className="footer-brand">
          <h2>FN Book</h2>
          <p>Análises, dados e checagens para combater a desinformação.</p>
        </div>
        <nav className="footer-column" aria-label="Navegação">
          <h3>Navegação</h3>
          <Link to="/">Início</Link>
          <Link to="/admin-area">Área administrativa</Link>
        </nav>
        <nav className="footer-column" aria-label="Institucional">
          <h3>Institucional</h3>
          <Link to="/about">Sobre nós</Link>
        </nav>
        <section className="footer-newsletter" aria-labelledby="footer-newsletter-title">
          <h3 id="footer-newsletter-title">Newsletter</h3>
          <form onSubmit={handleNewsletterSubmit} onFocus={() => setShowNewsletterNotice(true)}>
            <input
              type="email"
              name="email"
              placeholder="Seu e-mail"
              aria-label="Seu e-mail para a newsletter"
            />
            <button type="submit">Inscrever</button>
          </form>
          {showNewsletterNotice && (
            <p className="newsletter-notice" role="status" aria-live="polite">
              A inscrição na newsletter ainda não está implementada.
            </p>
          )}
        </section>
      </div>
      <div className="footer-bottom">
        <p>© {new Date().getFullYear()} FNBook · Projeto integrador</p>
      </div>
    </footer>
  )
}
