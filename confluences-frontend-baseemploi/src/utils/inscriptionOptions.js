// Listes de choix de la rubrique "Inscriptions" — reprises des tableaux Excel. Utilisées dans
// des v-combobox : une valeur hors liste reste possible.

export const STATUTS_BENEFICIAIRE = [
  'Nouveau-elle',
  'Renouvelé-e 1',
  'Renouvelé-e 2',
  'Renouvelé-e 3',
  'Renouvelé-e 4',
  'De A1 - renouvelé-e 1',
  'Interrompu',
]

export const OBJECTIFS_ATTEINTS = ['oui', 'partiellement', 'non']

export const ORIENTATIONS = [
  'Renouv. de la MIS',
  'MIS RLS',
  'Passage en A2',
  'Autre (précisez)',
  'Sans solution',
  // Choisi sur la fiche de présence (« Non reconduit ») : dossier archivé après la session.
  'Non reconduit·e',
]

export const NIVEAUX = ['A1.1', 'A1.2', 'A2.1', 'A2.2', 'B1.1', 'B1.2']

export const MANDANTS = ['CSIR', 'CSR']

// « AS informé-e – Pas de place » : case datée sur la candidature, indépendante du statut (la
// personne garde sa liste d'attente et son niveau). Sert de liste dans l'onglet Candidat·e·s.
export const PAS_DE_PLACE = 'AS informé-e – Pas de place'
export const PAS_DE_PLACE_COULEUR = '#8D6E63'

export const STATUTS_CANDIDATURE = [
  'À évaluer',
  // Posé automatiquement quand une évaluation complète (date + texte) est enregistrée.
  'Évalué·e',
  'AS à contacter',
  'Attente du retour AS',
  'En attente A1 F&I',
  'En attente A2 F&I',
  'En attente A1 Télécours',
  'En attente A2 Télécours',
  'Inscrit-e',
  'Retiré-e',
]

// ─── Motif du contact avec l'AS ───
// Exigé uniquement au passage (ou au retour) en « AS à contacter ». « Attente du retour AS »
// n'exige rien et conserve le motif saisi sous « AS à contacter ». Mêmes règles que l'API
// (MotifsContactAS.cs).
export const STATUTS_AVEC_MOTIF = ['AS à contacter']
// Statuts du suivi avec l'AS : le dernier motif saisi reste affiché.
export const STATUTS_SUIVI_AS = ['AS à contacter', 'Attente du retour AS']
// Joignabilité : commentaire obligatoire dès la deuxième occurrence.
export const MOTIFS_JOIGNABILITE = ['Numéro de téléphone manquant', 'Numéro de téléphone erroné', 'Ne répond pas']
// Commentaire toujours obligatoire.
export const MOTIFS_COMMENTAIRE_OBLIGATOIRE = [
  'Participant·e peu motivé·e', 'Problème de santé', 'Demande à vérifier', 'Autre mesure en cours', 'Autre',
]
export const MOTIFS_SANS_COMMENTAIRE = ['Évalué·e']
export const MOTIFS_CONTACT_AS = [...MOTIFS_JOIGNABILITE, ...MOTIFS_COMMENTAIRE_OBLIGATOIRE, ...MOTIFS_SANS_COMMENTAIRE]

// Le commentaire est-il obligatoire pour ce motif ? `historique` = changements de statut déjà
// enregistrés pour la candidature (pour compter les problèmes de téléphone précédents).
export function commentaireMotifObligatoire(motif, historique = []) {
  if (MOTIFS_COMMENTAIRE_OBLIGATOIRE.includes(motif)) return true
  if (MOTIFS_JOIGNABILITE.includes(motif)) return historique.some(h => MOTIFS_JOIGNABILITE.includes(h.motif))
  return false
}

// Mesure visée par une candidature ; pour F&I, le niveau (A1/A2) est porté par le statut.
export const MESURES = ['F&I', 'Télécours']

// Abréviation affichée dans la pastille de la liste des candidat·e·s.
export const abreviationMesure = (m) =>
  m === 'Télécours' ? 'FenT' : (m === 'F&I' || m === 'A1' || m === 'A2') ? 'F&I' : '?'

// Couleurs propres à chaque mesure et à chaque mandant, pour les distinguer d'un coup d'œil.
export const couleurMesure = (m) =>
  m === 'Télécours' ? '#5E35B1' : (m === 'F&I' || m === 'A1' || m === 'A2') ? '#00897B' : '#90A4AE'
export const couleurMandant = (m) => ({ CSR: '#1565C0', CSIR: '#C2185B' }[m] || '#78909C')

// Groupe (télécours / F&I A1 / F&I A2) d'une candidature — même règle que l'API
// (InscriptionsController.GroupeCandidature).
export function groupeCandidature(mesure, statut) {
  if (mesure === 'Télécours') return 'telecours'
  if (mesure === 'F&I' || mesure === 'A1' || mesure === 'A2') {
    return mesure === 'A2' || /\bA2\b/.test(statut || '') ? 'fi_a2' : 'fi_a1'
  }
  return null
}

// Mesure impliquée par un statut "En attente A1/A2 F&I/Télécours" (null pour les autres).
export const mesureDuStatut = (statut) =>
  /^En attente A[12] F&I$/.test(statut || '') ? 'F&I'
    : /^En attente A[12] Télécours$/.test(statut || '') ? 'Télécours'
    : null

export const CIVILITES = ['Madame', 'Monsieur']

// Télécours : équipement dont dispose la personne.
export const EQUIPEMENTS_TELECOURS = ['Tablette', 'Ordinateur', 'Tablette et ordinateur', 'Aucun']

// Couleur de chaque statut de candidature (liseré, pastille, récapitulatif). `ink` = couleur du
// texte de la pastille quand la couleur de fond est trop claire pour être lue (jaune, vert clair).
export const STATUT_CANDIDATURE_COULEURS = {
  'À évaluer': { color: '#EF6C00' },
  'Évalué·e': { color: '#7E57C2' },
  'AS à contacter': { color: '#D32F2F' },
  'Attente du retour AS': { color: '#FBC02D', ink: '#8D6E00' },
  // Listes d'attente : vert clair / foncé pour F&I, turquoise clair / foncé pour le télécours.
  'En attente A1 F&I': { color: '#81C784', ink: '#2E7D32' },
  'En attente A2 F&I': { color: '#1B5E20' },
  'En attente A1 Télécours': { color: '#80CBC4', ink: '#00695C' },
  'En attente A2 Télécours': { color: '#00695C' },
  'Inscrit-e': { color: '#1976D2' },
  'Retiré-e': { color: '#BDBDBD', ink: '#757575' },
}
const couleurStatut = (s) => STATUT_CANDIDATURE_COULEURS[s] || { color: '#90A4AE' }
export const statutCandidatureColor = (s) => couleurStatut(s).color
export const statutCandidatureInk = (s) => couleurStatut(s).ink || couleurStatut(s).color

export const asLabel = (a) => {
  if (!a) return ''
  const name = [a.prenom, a.nom].filter(Boolean).join(' ')
  return name ? `${name} (${a.email})` : a.email
}

// Message d'erreur lisible d'une réponse API (BadRequest("...") arrive encodé en JSON).
// Toujours une raison compréhensible : jamais un simple « Erreur lors de l'enregistrement ».
export async function readApiError(res, fallback = "Erreur lors de l'enregistrement.") {
  const text = await res.text().catch(() => '')
  let message = ''
  try {
    const json = JSON.parse(text)
    if (typeof json === 'string') message = json
    else if (json?.errors && typeof json.errors === 'object') {
      // Données refusées avant même l'enregistrement (date ou nombre mal saisi…).
      const champs = Object.keys(json.errors).map(k => k.replace(/^\$\.?/, '')).filter(Boolean)
      message = champs.length
        ? `valeur non valide pour : ${champs.join(', ')}. Vérifiez la saisie (date au format jj.mm.aaaa, nombres…).`
        : (json.title || '')
    } else message = json?.title || json?.message || ''
  } catch {
    // Page d'erreur HTML ou texte brut : seul un texte court est montré tel quel.
    message = text && text.length < 300 && !/^\s*</.test(text) ? text : ''
  }
  if (message) return message
  if (res.status === 401) return 'session expirée : reconnectez-vous puis réessayez.'
  if (res.status === 403) return "vous n'avez pas les droits pour cette modification."
  if (res.status === 404) return 'élément introuvable (supprimé entre-temps ?) : rechargez la page.'
  if (res.status === 413) return 'fichier ou contenu trop volumineux.'
  if (res.status >= 500) return `erreur du serveur (${res.status}) : rien n'a été enregistré. Réessayez ; si cela continue, signalez-le avec l'heure.`
  return `${fallback} (erreur ${res.status})`
}

// Longueurs maximales en base des champs texte d'une candidature (Candidature.cs) : vérifiées
// à la saisie pour expliquer tout de suite pourquoi l'enregistrement serait refusé.
export const LIMITES_CANDIDATURE = {
  telephone: { max: 50, label: 'Téléphone' },
  email: { max: 200, label: 'E-mail' },
  nom: { max: 100, label: 'Nom' },
  prenom: { max: 100, label: 'Prénom' },
  origine: { max: 100, label: "Pays d'origine" },
  transmissionAS: { max: 200, label: "Transmission à l'AS" },
}
export const tropLong = (valeur, max) => typeof valeur === 'string' && valeur.trim().length > max

// ─── Groupes et sessions (même logique que Bilans & attestations / Accomp. & Ateliers) ───

// statutAttente : statut proposé pour un·e candidat·e créé·e depuis la vue d'une session.
export const GROUPES = [
  { label: 'Télécours', value: 'telecours', mesure: 'Télécours', statutAttente: null },
  { label: 'F&I A1', value: 'fi_a1', mesure: 'F&I', statutAttente: 'En attente A1 F&I' },
  { label: 'F&I A2', value: 'fi_a2', mesure: 'F&I', statutAttente: 'En attente A2 F&I' },
]

const MOIS = ['janv.', 'févr.', 'mars', 'avr.', 'mai', 'juin', 'juil.', 'août', 'sept.', 'oct.', 'nov.', 'déc.']
const fmtJourMois = (d) => `${d.getDate()} ${MOIS[d.getMonth()]}`

// Sessions d'un groupe d'après le calendrier de formation (SessionFormation), triées par date.
// Le numéro est le rang de la session dans son année (S1, S2...), ce qui correspond au
// SessionNumberId des inscriptions. Une session "à planifier" est ajoutée après la dernière
// du calendrier, pour pouvoir préparer la suivante avant qu'elle y soit saisie.
//
// minAVenir : nombre minimal de sessions proposées après la session en cours — complété par des
// sessions "à planifier" (listes d'attente qui portent parfois loin dans le temps).
export function sessionsDuGroupe(calendarSessions, groupe, { minAVenir = 1 } = {}) {
  const rangParAnnee = {}
  const list = (calendarSessions || [])
    .filter(s => (s.type || '').toLowerCase() === groupe && s.startDate)
    .sort((a, b) => new Date(a.startDate) - new Date(b.startDate))
    .map(s => {
      const start = new Date(s.startDate)
      const end = s.endDate ? new Date(s.endDate) : null
      const year = start.getFullYear()
      const number = (rangParAnnee[year] = (rangParAnnee[year] || 0) + 1)
      return {
        year, number, key: `${year}-${number}`, start, end, planned: false,
        label: `Session ${number} — ${year}`,
        dates: end ? `${fmtJourMois(start)} – ${fmtJourMois(end)} ${end.getFullYear()}` : `À partir du ${fmtJourMois(start)} ${year}`,
      }
    })

  const ajouterSuivante = () => {
    const last = list[list.length - 1]
    const next = !last ? { year: new Date().getFullYear(), number: 1 }
      : last.number >= 4 ? { year: last.year + 1, number: 1 }
      : { year: last.year, number: last.number + 1 }
    list.push({
      ...next, key: `${next.year}-${next.number}`, start: null, end: null, planned: true,
      label: `Session ${next.number} — ${next.year}`,
      dates: 'Pas encore dans le calendrier de formation',
    })
  }
  ajouterSuivante()
  const courante = indexSessionCourante(list)
  while (list.length - 1 - courante < minAVenir) ajouterSuivante()
  return list
}

// Session "en cours" d'un groupe : celle qui contient aujourd'hui, sinon la prochaine à venir,
// sinon la dernière passée.
export function indexSessionCourante(sessions) {
  const now = new Date()
  let idx = sessions.findIndex(s => s.start && s.end && s.start <= now && now <= s.end)
  if (idx < 0) idx = sessions.findIndex(s => s.start && s.start > now)
  if (idx < 0) idx = sessions.findLastIndex(s => !s.planned)
  return Math.max(0, idx)
}

export const isRenouvellement = (orientation) =>
  !!orientation && (orientation.toLowerCase().startsWith('renouv') || orientation === 'Passage en A2')

// ─── Couleurs de statut (liseré des lignes + barre récapitulative, cf. scss/inscriptions.css) ───

export const RAIL = {
  nouveau: 'var(--st-nouveau)',
  renouvele: 'var(--st-renouvele)',
  prevu: 'var(--st-prevu)',
  candidat: 'var(--st-candidat)',
  interrompu: 'var(--st-interrompu)',
  autre: 'var(--st-autre)',
}

// Statut par défaut quand rien n'est saisi : d'après le nombre de sessions déjà suivies.
export const statutDeduit = (p) => p.sessionsPrecedentes > 0 ? `Renouvelé-e ${p.sessionsPrecedentes}` : 'Nouveau-elle'

// Catégorie d'un·e inscrit·e d'après son statut de la session (saisi ou déduit).
export function categorieInscrit(p) {
  if (p.dateFinParticipation || p.statutBeneficiaire === 'Interrompu') return 'interrompu'
  const s = (p.statutBeneficiaire || statutDeduit(p)).toLowerCase()
  if (s.startsWith('nouveau')) return 'nouveau'
  if (s.includes('renouvel')) return 'renouvele'
  return 'autre'
}

export const railCandidature = (statut) => statutCandidatureColor(statut)

// Nom de famille en majuscules, comme dans le reste de la base.
export const nomMaj = (nom) => (nom || '').toLocaleUpperCase('fr-CH')

export const initiales = (prenom, nom) =>
  `${(prenom || '').trim()[0] || ''}${(nom || '').trim()[0] || ''}`.toUpperCase() || '?'

// Responsable de formation (évaluations) : seule personne pour qui l'adresse du/de la candidat·e
// est exigée, à l'enregistrement de l'évaluation. Identifiée par son e-mail de connexion
// (VITE_RESPONSABLES_FORMATION, liste séparée par des virgules) ou, à défaut, par son prénom.
const RESPONSABLES_FORMATION = (import.meta.env.VITE_RESPONSABLES_FORMATION || '')
  .split(',').map(e => e.trim().toLowerCase()).filter(Boolean)
export function estResponsableFormation(profile) {
  if (!profile) return false
  const email = (profile.email || profile.preferred_username || '').toLowerCase()
  if (RESPONSABLES_FORMATION.length) return RESPONSABLES_FORMATION.includes(email)
  return /^caroline\b/i.test(profile.given_name || profile.name || '')
}
