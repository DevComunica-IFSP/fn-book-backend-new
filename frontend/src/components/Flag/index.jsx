import './style.css'

/* eslint-disable react/prop-types */
export default function Flag({ truth }) {
    if (truth === null || truth === undefined) {
        return <p className="text-unverified">Não verificada</p>
    }

    return <p className={truth ? 'text-true' : 'text-false'}>
        {truth ? 'Verdadeiro' : 'Falso'}
    </p>
}
