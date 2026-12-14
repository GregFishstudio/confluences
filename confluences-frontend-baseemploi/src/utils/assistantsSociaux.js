// Carnet des assistant·e·s sociaux·ales (AS) : chargé une fois, partagé par les écrans qui
// affichent ou recherchent un·e AS (fiche participant·e, expériences professionnelles…).
import { ref } from 'vue'
import API_BASE, { apiFetch } from '@/services/api'
import { normalizeSearch } from '@/utils/search'

const assistants = ref([])
let chargement = null

export function useAssistantsSociaux() {
  if (!chargement) {
    chargement = apiFetch(`${API_BASE}/api/AssistantsSociaux`)
      .then(async res => { if (res?.ok) assistants.value = await res.json() })
      .catch(() => { chargement = null })
  }
  return assistants
}

export const nomAS = (a) => [a?.prenom, a?.nom].filter(Boolean).join(' ')

// AS correspondant à un e-mail (insensible à la casse).
export const asParEmail = (email) => {
  const e = (email || '').trim().toLowerCase()
  return e ? assistants.value.find(a => (a.email || '').toLowerCase() === e) || null : null
}

// Initiales « MD » pour Marie Dupont (prénoms / noms composés : toutes les initiales).
export const initialesAS = (a) =>
  normalizeSearch(`${a?.prenom || ''} ${a?.nom || ''}`).split(/[\s-]+/).filter(Boolean).map(w => w[0]).join('')

// Recherche : initiales (« md », « mdu »), début du prénom/nom, ou partie de l'e-mail.
export function correspondAS(a, requete) {
  const q = normalizeSearch(requete || '').replace(/\s+/g, '')
  if (!q) return true
  const ini = initialesAS(a)
  if (ini && ini.startsWith(q)) return true
  const prenom = normalizeSearch(a?.prenom || ''), nom = normalizeSearch(a?.nom || '')
  // « mdup » : initiale du prénom + début du nom
  if (prenom && nom && q.length > 1 && q[0] === prenom[0] && nom.startsWith(q.slice(1))) return true
  return normalizeSearch(`${a?.prenom || ''} ${a?.nom || ''} ${a?.email || ''} ${a?.organisme || ''}`).replace(/\s+/g, '').includes(q)
}
