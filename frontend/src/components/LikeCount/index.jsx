import { AiOutlineLike } from 'react-icons/ai'
import './style.css'

/* eslint-disable react/prop-types */
export default function LikeCount({ count }) {
    const label = count === 1 ? 'curtida' : 'curtidas'

    return (
        <span className="like-count" aria-label={`${count} ${label}`} title={`${count} ${label}`}>
            <AiOutlineLike aria-hidden="true" />
            <span>{count}</span>
        </span>
    )
}
