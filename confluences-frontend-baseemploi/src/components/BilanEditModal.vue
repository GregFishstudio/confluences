<template>
  <v-dialog
    :model-value="modelValue"
    @update:model-value="closeModal"
    max-width="820px"
    scrollable
  >
    <v-card class="d-flex flex-column" style="max-height: 92vh;">

      <!-- ══ Toolbar ══════════════════════════════════════════════════════════ -->
      <v-toolbar flat color="primary" dark dense>
        <v-toolbar-title>
          Bilan :
          <strong>{{ stagiaireData?.prenom }} {{ stagiaireData?.nom }}</strong>
          <span class="text-caption ml-2" style="opacity:0.8;">
            ({{ stagiaireData?.niveau }} — Session {{ periodInfo?.quarter }} / {{ periodInfo?.year }})
          </span>
        </v-toolbar-title>
        <v-btn icon @click="closeModal"><v-icon>mdi-close</v-icon></v-btn>
      </v-toolbar>

      <!-- ══ Onglets ══════════════════════════════════════════════════════════ -->
      <v-tabs v-model="activeTab" bg-color="grey-lighten-4" color="primary" grow>
        <v-tab>
          <v-icon start size="small">mdi-text-box-outline</v-icon>
          Partie 1
        </v-tab>
        <v-tab v-if="hasSpecificTab">
          <v-icon start size="small">mdi-clipboard-list-outline</v-icon>
          Partie 2
        </v-tab>
        <v-tab>
          <v-icon start size="small">mdi-flag-checkered</v-icon>
          Partie 3
        </v-tab>
        <v-tab value="historique">
          <v-icon start size="small">mdi-history</v-icon>
          Bilans précédents
          <v-chip v-if="precedents.length" size="x-small" class="ml-2" variant="tonal">{{ precedents.length }}</v-chip>
        </v-tab>
      </v-tabs>

      <v-alert v-if="fige" type="info" variant="tonal" density="compact" rounded="0" icon="mdi-lock-outline">
        <b>Bilan figé</b> : {{ raisonGel }} Il peut être consulté et imprimé, mais plus modifié.
      </v-alert>
      <v-alert v-else-if="limitesActives" type="info" variant="tonal" density="compact" rounded="0" icon="mdi-text-short">
        Dès 2027, chaque rubrique a une longueur maximale (compteur sous le champ) : la partie rédigée du bilan tient sur une page.
      </v-alert>
      <v-alert v-if="saveError" type="error" variant="tonal" density="compact" rounded="0" closable @click:close="saveError = ''">{{ saveError }}</v-alert>

      <!-- ══ Contenu ══════════════════════════════════════════════════════════ -->
      <v-card-text class="pa-4 flex-grow-1" style="overflow-y: auto;">

        <div v-if="isLoadingData" class="d-flex justify-center align-center py-10">
          <v-progress-circular indeterminate color="primary" />
        </div>

        <v-window v-else v-model="activeTab" class="pt-2">

          <!-- ──────────────────────────────────────────────────────────────── -->
          <!-- ONGLET 1 — Évaluation linguistique                              -->
          <!-- ──────────────────────────────────────────────────────────────── -->
          <v-window-item>
            <label class="text-caption font-weight-bold text-grey-darken-1">
              Évaluation linguistique / globale
            </label>
            <v-textarea
              v-model="bilanText"
              :readonly="fige" v-bind="limite('EvaluationText', bilanText)"
              label="Progrès, assiduité, acquis..."
              variant="outlined"
              rows="12"
              class="mt-1"
              auto-grow
            />
          </v-window-item>

          <!-- ──────────────────────────────────────────────────────────────── -->
          <!-- ONGLET 2 — Spécifique (F&I ou Télécours)                       -->
          <!-- ──────────────────────────────────────────────────────────────── -->
          <v-window-item v-if="hasSpecificTab">

            <!-- ── Bloc F&I ── -->
            <template v-if="isFrancaisIntegration">

              <!-- Insertion sociale -->
              <label class="text-caption font-weight-bold text-grey-darken-1">
                Insertion socioprofessionnelle
              </label>
              <v-textarea
                v-model="socialInsertionText"
                :readonly="fige" v-bind="limite('SocialInsertionText', socialInsertionText)"
                variant="outlined"
                density="compact"
                rows="3"
                class="mt-1 mb-4"
              />

              <!-- Compétences numériques -->
              <label class="text-caption font-weight-bold text-grey-darken-1">
                Compétences numériques
              </label>
              <v-textarea
                v-model="digitalSkillsText"
                :readonly="fige" v-bind="limite('DigitalSkillsText', digitalSkillsText)"
                variant="outlined"
                density="compact"
                rows="3"
                class="mt-1 mb-4"
              />

              <!-- ── Accompagnement individualisé — AUTOMATIQUE ── -->
              <div class="mb-1 d-flex align-center gap-2">
                <label class="text-caption font-weight-bold text-grey-darken-1">
                  Accompagnement individualisé
                </label>
                <v-chip size="x-small" color="primary" variant="tonal" class="ml-1">
                  Données de la session
                </v-chip>
                <v-progress-circular
                  v-if="isLoadingActivities"
                  indeterminate
                  size="14"
                  width="2"
                  color="primary"
                  class="ml-2"
                />
              </div>

              <!-- Tableau des activités récupérées -->
              <v-card
                variant="outlined"
                rounded="lg"
                class="mb-3"
                :color="accompanyingActivities.length ? 'blue-lighten-5' : 'grey-lighten-4'"
              >
                <v-card-text class="pa-3">

                  <div v-if="isLoadingActivities" class="text-caption text-grey text-center py-2">
                    Chargement des activités…
                  </div>

                  <div
                    v-else-if="accompanyingActivities.length === 0"
                    class="text-caption text-grey text-center py-2"
                  >
                    <v-icon size="small" color="grey-lighten-1" class="mr-1">mdi-information-outline</v-icon>
                    Aucune activité enregistrée pour cette session.
                  </div>

                  <div v-else class="d-flex flex-wrap gap-2">

                    <!-- Accompagnements -->
                    <template v-if="accoActivities.length">
                      <div class="w-100 text-caption font-weight-bold text-blue-darken-2 mb-1">
                        <v-icon size="x-small" class="mr-1">mdi-account-heart</v-icon>
                        Accompagnements
                      </div>
                      <v-chip
                        v-for="act in accoActivities"
                        :key="act.activityKey"
                        color="blue"
                        variant="tonal"
                        size="small"
                        class="mb-1"
                      >
                        <v-icon start size="x-small">mdi-calendar-check</v-icon>
                        {{ act.label }}
                        <strong class="ml-1">· {{ act.count }} séance{{ act.count > 1 ? 's' : '' }}</strong>
                      </v-chip>
                    </template>

                    <!-- Ateliers -->
                    <template v-if="atelierActivities.length">
                      <div class="w-100 text-caption font-weight-bold text-green-darken-2 mb-1 mt-2">
                        <v-icon size="x-small" class="mr-1">mdi-hammer-wrench</v-icon>
                        Ateliers
                      </div>
                      <v-chip
                        v-for="act in atelierActivities"
                        :key="act.activityKey"
                        color="green"
                        variant="tonal"
                        size="small"
                        class="mb-1"
                      >
                        <v-icon start size="x-small">mdi-calendar-check</v-icon>
                        {{ act.label }}
                        <strong class="ml-1">· {{ act.count }} séance{{ act.count > 1 ? 's' : '' }}</strong>
                      </v-chip>
                    </template>

                  </div>

                  <!-- Totaux -->
                  <div v-if="accompanyingActivities.length" class="d-flex gap-4 mt-3 pt-2 border-t">
                    <div class="text-caption text-grey">
                      <span class="font-weight-bold text-blue-darken-2">{{ totalAccoSeances }}</span>
                      séance{{ totalAccoSeances > 1 ? 's' : '' }} d'accompagnement
                    </div>
                    <div v-if="totalAtelierSeances > 0" class="text-caption text-grey">
                      <span class="font-weight-bold text-green-darken-2">{{ totalAtelierSeances }}</span>
                      séance{{ totalAtelierSeances > 1 ? 's' : '' }} d'atelier
                    </div>
                  </div>

                </v-card-text>
              </v-card>

              <!-- Note complémentaire libre -->
              <label class="text-caption font-weight-bold text-grey-darken-1">
                Notes complémentaires (accompagnement)
              </label>
              <v-textarea
                v-model="individualAccompanyingText"
                :readonly="fige" v-bind="limite('IndividualAccompanyingText', individualAccompanyingText)"
                variant="outlined"
                density="compact"
                rows="3"
                class="mt-1"
                placeholder="Remarques supplémentaires sur l'accompagnement individualisé..."
              />

            </template>

            <!-- ── Bloc Télécours ── -->
            <template v-else-if="isTelecours">
              <label class="text-caption font-weight-bold text-grey-darken-1">
                Visites à domicile
              </label>
              <v-textarea
                v-model="homeVisitsText"
                :readonly="fige" v-bind="limite('HomeVisitsText', homeVisitsText)"
                variant="outlined"
                rows="10"
                class="mt-1"
                placeholder="Compte rendu des visites…"
              />
            </template>

          </v-window-item>

          <!-- ──────────────────────────────────────────────────────────────── -->
          <!-- ONGLET 3 — Synthèse / Perspectives                             -->
          <!-- ──────────────────────────────────────────────────────────────── -->
          <v-window-item>
            <div class="d-flex align-center mb-2 gap-2">
              <v-icon :color="perspectiveConfig.color">{{ perspectiveConfig.icon }}</v-icon>
              <span class="text-subtitle-2 font-weight-bold" :class="`text-${perspectiveConfig.color}`">
                {{ perspectiveConfig.label }}
              </span>
            </div>

            <v-textarea
              v-model="followUpActions"
              :readonly="fige" v-bind="limite('FollowUpActions', followUpActions)"
              :color="perspectiveConfig.color"
              variant="outlined"
              rows="10"
              :placeholder="perspectiveConfig.placeholder"
              :clearable="!fige"
              auto-grow
            />

            <div class="d-flex align-center mt-2 text-grey-darken-1">
              <v-icon size="16" class="mr-1">mdi-information-outline</v-icon>
              <span class="text-caption font-style-italic">
                Ce texte sera automatiquement intégré en bas du document PDF final.
              </span>
            </div>

            <!-- Objectifs — section distincte, propre à Télécours -->
            <template v-if="isTelecours">
              <v-divider class="my-4" />
              <div class="d-flex align-center mb-2 gap-2">
                <v-icon color="deep-purple">mdi-bullseye-arrow</v-icon>
                <span class="text-subtitle-2 font-weight-bold text-deep-purple">Objectifs</span>
              </div>
              <v-textarea
                v-model="objectivesText"
                :readonly="fige" v-bind="limite('ObjectivesText', objectivesText)"
                color="deep-purple"
                variant="outlined"
                rows="6"
                placeholder="Indiquez les objectifs fixés pour la suite du parcours."
                :clearable="!fige"
                auto-grow
              />
            </template>
          </v-window-item>

          <!-- ──────────────────────────────────────────────────────────────── -->
          <!-- Bilans des sessions précédentes (lecture seule)                -->
          <!-- ──────────────────────────────────────────────────────────────── -->
          <v-window-item value="historique">
            <div v-if="isLoadingPrecedents" class="d-flex justify-center py-6"><v-progress-circular indeterminate color="primary" /></div>
            <div v-else-if="!precedents.length" class="text-body-2 text-grey text-center py-6">Aucun bilan pour les sessions précédentes.</div>
            <v-expansion-panels v-else variant="accordion" :model-value="[0]" multiple>
              <v-expansion-panel v-for="b in precedents" :key="`${b.year}-${b.number}`">
                <v-expansion-panel-title>
                  <div class="d-flex flex-wrap align-center ga-2">
                    <b>Session {{ b.number }} — {{ b.year }}</b>
                    <span v-if="b.classe" class="text-caption text-medium-emphasis">{{ b.classe }}</span>
                    <v-chip v-if="b.oralLevel || b.writtenLevel" size="small" color="primary" variant="tonal">
                      Niveau : {{ niveauTexte(b) }}
                    </v-chip>
                  </div>
                </v-expansion-panel-title>
                <v-expansion-panel-text>
                  <div v-for="r in rubriquesPrecedent(b)" :key="r.titre" class="mb-3">
                    <div class="text-caption font-weight-bold text-primary">{{ r.titre }}</div>
                    <div class="text-body-2 bilan-precedent">{{ r.texte }}</div>
                  </div>
                </v-expansion-panel-text>
              </v-expansion-panel>
            </v-expansion-panels>
          </v-window-item>
        </v-window>
      </v-card-text>

      <v-divider />

      <!-- ══ Actions ══════════════════════════════════════════════════════════ -->
      <v-card-actions class="bg-grey-lighten-5 pa-4">
        <v-spacer />
        <v-btn variant="text" color="grey-darken-1" @click="closeModal" :disabled="isSaving">
          Annuler
        </v-btn>
        <v-btn v-if="!fige" color="primary" variant="flat" @click="saveBilan" :loading="isSaving" :disabled="!!depassements.length">
          <v-icon start>mdi-content-save</v-icon>
          Enregistrer
        </v-btn>
      </v-card-actions>

    </v-card>
  </v-dialog>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import API_BASE from '@/services/api'
import { readApiError } from '@/utils/inscriptionOptions'
import { ANNEE_LIMITES, LIMITES_FI, LIMITES_TELECOURS, nettoyer } from '@/utils/bilanRegles'

// ─── Props & Emits ────────────────────────────────────────────────────────────
const props = defineProps({
  modelValue:    { type: Boolean, default: false },
  stagiaireData: { type: Object,  required: true },
  periodInfo:    { type: Object,  required: true },
})
const emit = defineEmits(['update:modelValue', 'bilan-saved'])

// ─── State ────────────────────────────────────────────────────────────────────
const activeTab                  = ref(0)
const isLoadingData              = ref(false)
const isLoadingActivities        = ref(false)
const isSaving                   = ref(false)

// Champs bilan
const bilanText                  = ref('')
const followUpActions            = ref('')
const socialInsertionText        = ref('')
const digitalSkillsText          = ref('')
const individualAccompanyingText = ref('')
const homeVisitsText             = ref('')
const objectivesText             = ref('')

// Bilan figé (session terminée) : lecture seule.
const fige                       = ref(false)
const raisonGel                  = ref('')
const saveError                  = ref('')

// Bilans des sessions précédentes
const precedents                 = ref([])
const isLoadingPrecedents        = ref(false)

// Activités d'accompagnement (depuis la matrice)
// Structure : [{ activityKey, label, type, count }]
const accompanyingActivities     = ref([])

// ─── Computed — type de mesure ────────────────────────────────────────────────
const isFrancaisIntegration = computed(() => {
  const type = (props.stagiaireData?.mesureType || '').toLowerCase()
  return type === 'fi_a1' || type === 'fi_a2' || type.includes('intégration') || type.includes('integration')
})

const isTelecours = computed(() => {
  const type = (props.stagiaireData?.mesureType || '').toLowerCase()
  return type === 'telecours' || type.includes('télécours') || type.includes('telecours')
})

const hasSpecificTab = computed(() => isFrancaisIntegration.value || isTelecours.value)

// ─── Computed — filtres par type d'activité ───────────────────────────────────
const accoActivities = computed(() =>
  accompanyingActivities.value.filter(a => a.type === 'acco')
)
const atelierActivities = computed(() =>
  accompanyingActivities.value.filter(a => a.type === 'atelier')
)
const totalAccoSeances = computed(() =>
  accoActivities.value.reduce((s, a) => s + a.count, 0)
)
const totalAtelierSeances = computed(() =>
  atelierActivities.value.reduce((s, a) => s + a.count, 0)
)

// ─── Computed — config texte synthèse ────────────────────────────────────────
const perspectiveConfig = computed(() => {
  if (isTelecours.value) {
    return {
      label:       'Insertion sociale',
      icon:        'mdi-account-group-outline',
      color:       'teal-darken-1',
      placeholder: 'Décrivez ici les démarches d\'insertion et l\'évolution sociale du participant.',
    }
  }
  return {
    label:       'Perspectives / Objectifs',
    icon:        'mdi-trending-up',
    color:       'primary',
    placeholder: 'Indiquez les actions à entreprendre et les objectifs pour la suite du parcours.',
  }
})

// ─── Longueur maximale par rubrique (dès 2027) ───────────────────────────────
const limitesActives = computed(() => Number(props.periodInfo?.year) >= ANNEE_LIMITES)
const limites = computed(() => !limitesActives.value ? {} : (isTelecours.value ? LIMITES_TELECOURS : LIMITES_FI))
const NOMS_RUBRIQUES = {
  EvaluationText: 'Cours de français', SocialInsertionText: 'Insertion socio-professionnelle',
  DigitalSkillsText: "Utilisation de l'informatique", IndividualAccompanyingText: 'Notes d’accompagnement',
  HomeVisitsText: 'Visites à domicile', ObjectivesText: 'Objectifs',
}
const nomRubrique = (champ) => champ === 'FollowUpActions' ? perspectiveConfig.value.label : NOMS_RUBRIQUES[champ]
// Attributs du champ : compteur et message si trop long (rien avant 2027).
function limite(champ, valeur) {
  const max = limites.value[champ]
  if (!max) return {}
  const n = nettoyer(valeur).length
  return {
    counter: max,
    persistentCounter: true,
    counterValue: () => n,
    hint: `${max} caractères au maximum (environ ${Math.round(max / 105)} lignes du PDF)`,
    persistentHint: true,
    errorMessages: n > max ? [`Trop long : ${n} caractères sur ${max}. Raccourcissez pour que le bilan tienne sur une page.`] : [],
  }
}
const valeursChamps = () => ({
  EvaluationText: bilanText.value, SocialInsertionText: socialInsertionText.value, DigitalSkillsText: digitalSkillsText.value,
  IndividualAccompanyingText: individualAccompanyingText.value, HomeVisitsText: homeVisitsText.value,
  FollowUpActions: followUpActions.value, ObjectivesText: objectivesText.value,
})
const depassements = computed(() => Object.entries(limites.value)
  .map(([champ, max]) => ({ champ, max, n: nettoyer(valeursChamps()[champ]).length }))
  .filter(d => d.n > d.max))

// ─── Bilans précédents ────────────────────────────────────────────────────────
const niveauTexte = (b) => b.oralLevel && b.writtenLevel && b.oralLevel !== b.writtenLevel
  ? `oral ${b.oralLevel} · écrit ${b.writtenLevel}` : (b.oralLevel || b.writtenLevel)
function rubriquesPrecedent(b) {
  const tele = /t[ée]l[ée]/i.test(b.classe || '') || (!!b.homeVisitsText && !b.socialInsertionText)
  const list = tele
    ? [['Cours de français', b.evaluationText], ['Visites à domicile', b.homeVisitsText], ['Insertion sociale', b.followUpActions], ['Objectifs', b.objectivesText]]
    : [['Cours de français', b.evaluationText], ['Insertion socio-professionnelle', b.socialInsertionText], ["Utilisation de l'informatique", b.digitalSkillsText],
       ['Accompagnement individualisé (notes)', b.individualAccompanyingText], ['Perspectives et objectifs', b.followUpActions]]
  return list.filter(([, t]) => t && t.trim()).map(([titre, texte]) => ({ titre, texte: nettoyer(texte) }))
}
const fetchPrecedents = async () => {
  isLoadingPrecedents.value = true
  precedents.value = []
  const userId = props.stagiaireData?.id || props.stagiaireData?.stagiaireId
  const { year, quarter } = props.periodInfo
  try {
    const res = await fetch(`${API_BASE}/api/documents/bilans-precedents/${userId}?year=${year}&quarter=${quarter}`,
      { headers: { Authorization: `Bearer ${localStorage.getItem('access_token')}` } })
    if (res.ok) precedents.value = await res.json()
  } catch (e) {
    console.error('Erreur chargement bilans précédents:', e)
  } finally {
    isLoadingPrecedents.value = false
  }
}

// ─── Watcher — ouvre la modal ────────────────────────────────────────────────
watch(() => props.modelValue, async (isOpen) => {
  if (isOpen) {
    activeTab.value = 0
    resetForm()
    fetchPrecedents()
    await fetchBilanData()
    if (isFrancaisIntegration.value) {
      await fetchAccompanyingActivities()
    }
  }
})

// ─── Méthodes ─────────────────────────────────────────────────────────────────
const closeModal = () => emit('update:modelValue', false)

const resetForm = () => {
  bilanText.value                  = ''
  followUpActions.value            = ''
  socialInsertionText.value        = ''
  digitalSkillsText.value          = ''
  individualAccompanyingText.value = ''
  homeVisitsText.value             = ''
  objectivesText.value             = ''
  accompanyingActivities.value     = []
  fige.value                       = false
  raisonGel.value                  = ''
  saveError.value                  = ''
}

// ── Fetch données bilan existant ──────────────────────────────────────────────
const fetchBilanData = async () => {
  isLoadingData.value = true
  const userId  = props.stagiaireData?.id || props.stagiaireData?.stagiaireId
  const { year, quarter } = props.periodInfo
  const token   = localStorage.getItem('access_token')

  try {
    const res = await fetch(
      `${API_BASE}/api/documents/bilan-session-data/${userId}?year=${year}&quarter=${quarter}`,
      { headers: { Authorization: `Bearer ${token}` } }
    )
    if (res.ok) {
      const text = await res.text()
      if (text) {
        const data                       = JSON.parse(text)
        bilanText.value                  = data.evaluationText              || ''
        followUpActions.value            = data.followUpActions             || ''
        socialInsertionText.value        = data.socialInsertionText         || ''
        digitalSkillsText.value          = data.digitalSkillsText           || ''
        individualAccompanyingText.value = data.individualAccompanyingText  || ''
        homeVisitsText.value             = data.homeVisitsText              || ''
        objectivesText.value             = data.objectivesText              || ''
        fige.value                       = !!data.fige
        raisonGel.value                  = data.raisonGel || ''
      }
    }
  } catch (e) {
    console.error('Erreur chargement données bilan:', e)
  } finally {
    isLoadingData.value = false
  }
}

// ── Fetch activités d'accompagnement depuis la matrice ────────────────────────
const fetchAccompanyingActivities = async () => {
  isLoadingActivities.value = true
  const userId  = props.stagiaireData?.id || props.stagiaireData?.stagiaireId
  const { year, quarter } = props.periodInfo
  const token   = localStorage.getItem('access_token')

  try {
    const res = await fetch(
      `${API_BASE}/api/accompanying/summary/${userId}?year=${year}&quarter=${quarter}`,
      { headers: { Authorization: `Bearer ${token}` } }
    )
    if (res.ok) {
      accompanyingActivities.value = await res.json()
    }
  } catch (e) {
    console.error('Erreur chargement activités accompagnement:', e)
    accompanyingActivities.value = []
  } finally {
    isLoadingActivities.value = false
  }
}

// ── Sauvegarde ────────────────────────────────────────────────────────────────
const saveBilan = async () => {
  if (fige.value) return
  saveError.value = ''
  if (depassements.value.length) {
    saveError.value = 'Bilan non enregistré, texte trop long : ' + depassements.value
      .map(d => `« ${nomRubrique(d.champ)} » ${d.n}/${d.max} caractères`).join(', ') + '.'
    return
  }
  isSaving.value = true

  const userId = props.stagiaireData?.id || props.stagiaireData?.stagiaireId
  if (!userId) {
    alert('Erreur : identifiant du/de la participant·e introuvable.')
    isSaving.value = false
    return
  }

  const payload = {
    stagiaireId:                 String(userId),
    year:                        parseInt(props.periodInfo.year),
    quarter:                     String(props.periodInfo.quarter),
    evaluationText:              nettoyer(bilanText.value),
    followUpActions:             nettoyer(followUpActions.value),
    selectedWorkshops:           [],
    socialInsertionText:         nettoyer(socialInsertionText.value),
    digitalSkillsText:           nettoyer(digitalSkillsText.value),
    individualAccompanyingText:  nettoyer(individualAccompanyingText.value),
    homeVisitsText:              nettoyer(homeVisitsText.value),
    objectivesText:              nettoyer(objectivesText.value),
    globalRate:                  parseFloat(props.stagiaireData?.globalRate || 0),
  }

  try {
    const token = localStorage.getItem('access_token')
    const res   = await fetch(`${API_BASE}/api/documents/save-bilan-session`, {
      method:  'POST',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
      body:    JSON.stringify(payload),
    })
    if (!res.ok) {
      saveError.value = `Bilan non enregistré : ${await readApiError(res)}`
      return
    }
    emit('bilan-saved', payload)
    closeModal()
  } catch (e) {
    console.error('Erreur BDD:', e)
    saveError.value = 'Bilan non enregistré : connexion au serveur impossible. Réessayez.'
  } finally {
    isSaving.value = false
  }
}
</script>
<style scoped>
.bilan-precedent { white-space: pre-line; }
</style>
