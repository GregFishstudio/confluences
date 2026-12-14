// Expériences professionnelles (stages, bénévolat…) : règles partagées par la liste, la fiche et
// la création. Mêmes règles que l'API (StagesController.GetSuivi).
import moment from 'moment'

const aFichier = (stage, cat) => (stage.stageFiles || []).some(f => (f.categorie || '').toLowerCase() === cat.toLowerCase())

// Expérience terminée : date de fin passée.
export const estTerminee = (stage) => !!stage.fin && moment(stage.fin).isBefore(moment(), 'day')

// Pièces manquantes : le contrat dès l'enregistrement, l'attestation et le rapport (s'ils sont
// requis) une fois l'expérience terminée.
export function piecesManquantes(stage) {
  const m = []
  if (!aFichier(stage, 'Contrat') && !stage.hasContract) m.push('Contrat signé')
  if (estTerminee(stage)) {
    if (stage.attestation && !aFichier(stage, 'Attestation') && !stage.attestationRecue) m.push('Attestation')
    if (stage.rapport && !aFichier(stage, 'Rapport') && !stage.rapportRecu) m.push('Rapport')
  }
  return m
}

// Sessions proposées pour rattacher une expérience (une expérience peut couvrir plusieurs
// sessions, ex. commencée en S4 2026 et poursuivie en S1 2027) : de l'an dernier à l'an prochain.
export function sessionsOptions(extra = []) {
  const y = new Date().getFullYear()
  const keys = []
  for (const year of [y - 1, y, y + 1]) for (let n = 1; n <= 4; n++) keys.push(`${year}-${n}`)
  for (const k of extra || []) if (k && !keys.includes(k)) keys.push(k)
  return keys.sort().map(k => ({ value: k, title: sessionLabel(k) }))
}
export const sessionLabel = (key) => { const [y, n] = String(key).split('-'); return `Session ${n} · ${y}` }
export const sessionCourt = (key) => { const [y, n] = String(key).split('-'); return `S${n} ${y}` }

// Couleurs des statuts d'annonce à l'AS (« À annoncer », « Annoncé »…).
export function couleurAnnonce(libelle) {
  const l = (libelle || '').toLowerCase()
  if (!l) return 'grey'
  if (l.startsWith('à annoncer') || l.startsWith('a annoncer')) return 'red'
  if (l.startsWith('annonc')) return 'success'
  return 'blue-grey'
}
export const estAAnnoncer = (libelle) => /^(à|a) annoncer/i.test(libelle || '')
