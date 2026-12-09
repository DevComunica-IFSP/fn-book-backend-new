import { useEffect } from 'react'
import { MapContainer, TileLayer, useMap } from 'react-leaflet'
import 'leaflet/dist/leaflet.css'
import L from 'leaflet'
import 'leaflet.markercluster'
import icon from '../../assets/vectors/location.svg'
import './style.css'

const customIcon = new L.Icon({
  iconUrl: icon,
  iconSize: [25, 41],
  iconAnchor: [12, 41],
  popupAnchor: [1, -34],
  shadowUrl: null,
  shadowSize: null,
})

function MapMarkers() {
  const map = useMap()

  useEffect(() => {
    const points = [
      [-23.5505, -46.6333],
      [-22.9068, -43.1729],
      [-15.7801, -47.9292],
      [-30.0346, -51.2177],
      [-19.8157, -43.9542],
      [-8.0476, -34.8770],
      [-12.9714, -38.5014],
      [-3.7172, -38.5437],
      [-9.6656, -35.7350],
      [-1.4558, -48.4903],
      [-23.1896, -46.8978],
      [-10.1855, -48.3442],
      [-16.6869, -49.2643],
      [-25.4284, -49.2670],
      [-9.1896, -40.3140],
      [-7.1159, -34.8610],
      [-5.8143, -35.2110],
      [-13.0020, -38.5126],
      [-19.8180, -43.9730],
      [-13.0061, -38.5092],
      [-29.6887, -53.8060],
      [-21.2577, -47.8515],
      [-8.0344, -34.9280],
      [-18.9170, -48.2742],
      [-22.2696, -47.6468],
      [-3.1193, -60.7019],
      [-15.7887, -47.8797],
      [-19.8192, -43.9704],
      [-4.9622, -39.3034],
      [-7.1643, -34.8526],
      [-17.7389, -41.7427],
      [-10.1733, -48.5933],
      [-21.1349, -47.3989],
      [-3.2357, -58.4026],
      [-13.5940, -38.4791],
      [-19.9373, -43.9511],
      [-5.7700, -35.5330],
      [-22.9112, -43.2096],
      [-13.3000, -42.5900],
      [-17.7875, -39.5174],
      [-8.0209, -35.1800],
      [-5.7771, -35.2191],
      [-27.5954, -48.5480],
      [-23.7000, -53.3800],
      [-10.5316, -37.3587],
      [-9.7443, -35.6814],
      [-21.1573, -49.3619],
      [-2.8275, -60.7118],
      [-14.7532, -43.2030],
      [-18.8810, -48.2760],
    ]

    const markerCluster = L.markerClusterGroup({
      iconCreateFunction: (cluster) => {
        const count = cluster.getChildCount()
        return L.divIcon({
          html: `<div class="map-cluster-count">${count}</div>`,
          className: '',
          iconSize: [40, 40],
        })
      },
    })

    points.forEach((point) => {
      L.marker(point, { icon: customIcon }).addTo(markerCluster)
    })

    markerCluster.addTo(map)
    return () => map.removeLayer(markerCluster)
  }, [map])

  return null
}

const cartoKey = import.meta.env.VITE_CARTO_BASEMAPS_KEY

const tiles = cartoKey
  ? {
      url: `https://basemaps.cartocdn.com/rastertiles/voyager/{z}/{x}/{y}.png?key=${cartoKey}`,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>, &copy; <a href="https://carto.com/attribution/">CARTO</a>',
    }
  : {
      url: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
    }

export default function MapWithClusters() {
  return (
    <MapContainer center={[-22.9099384, -47.0626332]} zoom={6} className="map-content">
      <TileLayer url={tiles.url} attribution={tiles.attribution} />
      <MapMarkers />
    </MapContainer>
  )
}
