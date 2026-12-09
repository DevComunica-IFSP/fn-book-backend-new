import { useState } from 'react'
import Flag from '../Flag'
import LikeCount from '../LikeCount'
import './style.css'

/* eslint-disable react/prop-types */
export default function MiniCard({ image, topic, flag, likeCount, title, text, link }) {
    const [isHovered, setIsHovered] = useState(false);

    const handleMouseEnter = () => {
        setIsHovered(true)
    }

    const handleMouseLeave = () => {
        setIsHovered(false)
    }

    return (
        <div onClick={link}
            onMouseEnter={handleMouseEnter}
            onMouseLeave={handleMouseLeave}
        >
            <div className="card-container">
                <div className="card-image" style={{
                    backgroundImage: image
                        ? isHovered
                            ? `url(${image})`
                            : `linear-gradient(180deg, rgba(0, 0, 0, 0) 65%, #000 100%), url(${image})`
                        : 'none',
                    backgroundColor: image ? 'transparent' : '#b8b2a7',
                    transition: 'background 0.8s ease',
                    marginBottom: '15px'
                }}>
                    <p className="topic">{topic}</p>
                </div>
                <Flag truth={flag} />
                <h1 className="mini-card-title">{title}</h1>
                <p className="mini-card-text">{text}</p>
                <LikeCount count={likeCount} />
            </div>
        </div>
    )
}
