/* eslint-disable react/prop-types */
import { useState } from 'react'

import Slider from 'react-slick'
import 'slick-carousel/slick/slick.css'
import 'slick-carousel/slick/slick-theme.css'
import MiniCard from '../MiniCard'
import ModalViewAllNews from '../ModalViewAllNews'
import { getSession, newsApi } from '../../services/api'
import './style.css'

const Carousel = ({ news, onViewRecorded }) => {
    const [modalOpen, setModalOpen] = useState(false)
    const [selectedCardData, setSelectedCardData] = useState(null)
    const [viewsError, setViewsError] = useState(null)
    const miniCardData = news.slice(3, 10)

    if (miniCardData.length === 0) {
        return null
    }

    const settings = {
        dots: true,
        infinite: false,
        speed: 500,
        slidesToShow: 5,
        slidesToScroll: 1,
        arrows: false,
        responsive: [
            {
                breakpoint: 1740,
                settings: {
                    slidesToShow: 4,
                    slidesToScroll: 1,
                    dots: true,
                }
            },
            {
                breakpoint: 1400,
                settings: {
                    slidesToShow: 3,
                    slidesToScroll: 1,
                    dots: true,
                }
            },
            {
                breakpoint: 1050,
                settings: {
                    slidesToShow: 2,
                    slidesToScroll: 1,
                }
            },
            {
                breakpoint: 690,
                settings: {
                    slidesToShow: 1,
                    slidesToScroll: 1,
                    gap: 2
                }
            }
        ]
    }

    const viewAllInformations = (cardData) => {
        setSelectedCardData(cardData)
        setViewsError(null)
        setModalOpen(true)
        if (!getSession()) return
        newsApi.registerView(cardData.id)
            .then((views) => {
                setSelectedCardData((current) =>
                    current?.id === cardData.id ? { ...current, views } : current
                )
                onViewRecorded?.(cardData.id, views)
            })
            .catch((error) => setViewsError({ id: cardData.id, message: error.message }))
    }

    const truncateText = (text, maxChars) => {
        return text.length > maxChars ? text.substring(0, maxChars) + "..." : text
    }

    return (
        <div className="container-main-carousel">
            <div className="container-carousel">
                <h2 className="title-carousel">Outras manchetes visitadas</h2>
                <Slider {...settings}>
                    {miniCardData.map((card, index) => (
                        <div key={card.id}>
                            <MiniCard
                                image={card.image}
                                topic={card.topic}
                                flag={card.flag}
                                likeCount={card.likeCount}
                                title={`#${index + 4} - ${card.title}`}
                                text={truncateText(card.text, 90)}
                                link={() => viewAllInformations(card)}
                            />

                        </div>
                    ))}
                </Slider>
            </div>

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

export default Carousel
