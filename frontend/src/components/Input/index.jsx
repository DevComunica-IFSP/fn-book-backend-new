import './style.css'

/* eslint-disable react/prop-types */
export default function Input({ inputType, inputId, inputName, inputPlaceholder, ...attributes }) {
    return (
        <div className="input-container">
            <input
                type={inputType}
                id={inputId}
                name={inputName}
                placeholder={inputPlaceholder}
                {...attributes}
            />
        </div>
    )
}