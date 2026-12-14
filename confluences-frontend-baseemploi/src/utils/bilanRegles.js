// Règles de rédaction des bilans — mêmes valeurs que l'API (Api/Documents/BilanRegles.cs).
// Longueur maximale par rubrique à partir de la session 1 de 2027 seulement : la partie
// rédactionnelle doit tenir sur une page A4. Une ligne du PDF ≈ 105 caractères.
export const ANNEE_LIMITES = 2027

export const LIMITES_FI = {
  EvaluationText: 840,
  SocialInsertionText: 530,
  DigitalSkillsText: 320,
  IndividualAccompanyingText: 210,
  FollowUpActions: 420,
}

export const LIMITES_TELECOURS = {
  EvaluationText: 840,
  HomeVisitsText: 530,
  FollowUpActions: 530,
  ObjectivesText: 420,
}

// Lignes vides et espaces superflus (copier-coller) retirés : même nettoyage que l'API.
export function nettoyer(texte) {
  if (!texte) return ''
  return texte.replace(/\r\n?/g, '\n').split('\n')
    .map(l => l.replace(/[ \t]/g, ' ').replace(/ {2,}/g, ' ').trim())
    .filter(Boolean)
    .join('\n')
    .trim()
}
