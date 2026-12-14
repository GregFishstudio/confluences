<!--
  Expériences professionnelles (stages, bénévolat et autres expériences) : passées, en cours et à
  venir, avec le statut d'annonce à l'AS et les pièces manquantes. Les dossiers incomplets et les
  expériences « À annoncer » remontent en tête de liste. Les doublons probables (même personne,
  même entreprise et même métier, dates qui se chevauchent) sont signalés et peuvent être fusionnés.
-->
<template>
  <v-container fluid class="pa-4 pa-md-6">
    <div class="d-flex align-center flex-wrap ga-2 mb-4">
      <div>
        <div class="text-h5 font-weight-bold text-primary">Expériences professionnelles</div>
        <div class="text-caption text-grey">Stages, bénévolat et autres expériences des participant·e·s</div>
      </div>
      <v-spacer />
      <v-btn variant="text" prepend-icon="mdi-refresh" :loading="loading" @click="load">Actualiser</v-btn>
      <CreateStage />
    </div>

    <!-- Chiffres clés : cliquer filtre la liste -->
    <div class="kpis mb-4">
      <div v-for="k in kpis" :key="k.key" class="kpi" :class="{ 'kpi--active': filtre === k.key }" @click="filtre = filtre === k.key ? 'toutes' : k.key">
        <v-icon :color="k.color" size="24" class="mr-3">{{ k.icon }}</v-icon>
        <div>
          <div class="kpi__value">{{ k.n }}</div>
          <div class="kpi__label">{{ k.label }}</div>
        </div>
      </div>
    </div>

    <v-card class="mb-4 elevation-1" rounded="lg">
      <v-card-text class="py-3 d-flex flex-wrap align-center ga-3">
        <v-text-field
          v-model="search" prepend-inner-icon="mdi-magnify" placeholder="Participant·e, entreprise, métier, AS…"
          variant="outlined" density="compact" hide-details clearable style="max-width: 320px; min-width: 220px"
        />
        <v-btn-toggle v-model="filtre" mandatory density="compact" variant="outlined" divided color="primary">
          <v-btn value="toutes" size="small">Toutes</v-btn>
          <v-btn value="en_cours" size="small">En cours</v-btn>
          <v-btn value="a_venir" size="small">À venir</v-btn>
          <v-btn value="passee" size="small">Passées</v-btn>
        </v-btn-toggle>
        <v-select
          v-model="fSession" :items="sessionFiltreOptions" label="Session" variant="outlined" density="compact"
          hide-details clearable style="max-width: 200px; min-width: 160px"
        />
      </v-card-text>
    </v-card>

    <v-card class="elevation-1" rounded="lg">
      <v-data-table
        :headers="headers" :items="rows" item-value="stageId" :loading="loading" :items-per-page="50"
        density="comfortable" hover class="exp-table"
        no-data-text="Aucune expérience ne correspond."
        @click:row="(_, { item }) => ouvrir(item)"
      >
        <template #item.participant="{ item }">
          <div class="font-weight-bold">{{ item.participant || '—' }}</div>
          <div class="text-caption text-grey">
            <template v-if="item.assistantSocialEmail">AS : {{ item.assistantSocialNom || item.assistantSocialEmail }}</template>
            <span v-else class="text-orange-darken-2">AS non renseigné·e</span>
          </div>
        </template>
        <template #item.intitule="{ item }">
          <div class="font-weight-medium">{{ item.nom || item.metier || '—' }}</div>
          <div class="text-caption text-grey">{{ [item.activite, item.nom ? item.metier : null, item.entreprise].filter(Boolean).join(' · ') }}</div>
        </template>
        <template #item.debut="{ item }">
          <div class="text-no-wrap">{{ fmt(item.debut) }} → {{ item.fin ? fmt(item.fin) : '…' }}</div>
          <v-chip size="x-small" label variant="tonal" :color="TEMPO[item.temporalite].color">{{ TEMPO[item.temporalite].label }}</v-chip>
        </template>
        <template #item.sessions="{ item }">
          <div class="d-flex flex-wrap ga-1">
            <v-chip v-for="k in item.sessionsKeys" :key="k" size="x-small" variant="outlined">{{ sessionCourt(k) }}</v-chip>
            <span v-if="!item.sessionsKeys?.length" class="text-caption text-grey">{{ item.session || '—' }}</span>
          </div>
        </template>
        <template #item.annonce="{ item }">
          <v-chip v-if="item.annonce" size="small" :color="couleurAnnonce(item.annonce)" :variant="estAAnnoncer(item.annonce) ? 'flat' : 'tonal'">{{ item.annonce }}</v-chip>
          <span v-else class="text-caption text-grey">—</span>
        </template>
        <template #item.pieces="{ item }">
          <div v-if="item.piecesManquantes.length" class="d-flex flex-wrap ga-1">
            <v-chip v-for="p in item.piecesManquantes" :key="p" size="x-small" color="orange-darken-2" variant="tonal" prepend-icon="mdi-alert-outline">{{ p }}</v-chip>
          </div>
          <v-icon v-else color="success" size="small" title="Dossier complet">mdi-check-circle</v-icon>
          <v-chip
            v-if="doublons.has(item.stageId)" size="x-small" color="purple" variant="flat" class="mt-1" prepend-icon="mdi-content-duplicate"
            title="Doublon probable : cliquer pour fusionner" @click.stop="ouvrirFusion(item)"
          >Doublon ?</v-chip>
        </template>
      </v-data-table>
    </v-card>

    <!-- Fusion de deux fiches en double -->
    <v-dialog v-model="fusion.ouvert" max-width="640">
      <v-card rounded="lg">
        <v-card-title class="py-4">Fusionner deux fiches</v-card-title>
        <v-card-text>
          <div class="text-body-2 mb-3">
            Choisissez la fiche à <b>garder</b>. Ses champs vides sont complétés par l'autre fiche ; les textes différents
            (remarques, bilan, suivi) sont mis bout à bout ; les fichiers et l'historique sont rattachés à la fiche gardée.
            L'autre fiche est ensuite supprimée. Rien n'est perdu.
          </div>
          <v-radio-group v-model="fusion.gardeId" hide-details>
            <v-radio v-for="c in fusion.candidats" :key="c.stageId" :value="c.stageId">
              <template #label>
                <div>
                  <div class="font-weight-bold">Fiche n° {{ c.stageId }} — {{ c.nom || c.metier }} · {{ c.entreprise || 'sans entreprise' }}</div>
                  <div class="text-caption">{{ fmt(c.debut) }} → {{ c.fin ? fmt(c.fin) : '…' }} · {{ c.nbFichiers }} fichier(s) · annonce : {{ c.annonce || '—' }}</div>
                </div>
              </template>
            </v-radio>
          </v-radio-group>
          <v-alert v-if="fusion.erreur" type="error" variant="tonal" density="compact" class="mt-3">{{ fusion.erreur }}</v-alert>
        </v-card-text>
        <v-card-actions class="d-flex justify-end">
          <v-btn variant="text" @click="fusion.ouvert = false">Annuler</v-btn>
          <v-btn color="purple" variant="flat" :loading="fusion.enCours" :disabled="!fusion.gardeId" @click="fusionner">Fusionner</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </v-container>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import moment from 'moment'
import API_BASE, { apiFetch } from '@/services/api'
import CreateStage from '@/components/CreateStage.vue'
import { matchesSearch } from '@/utils/search'
import { useListMemory } from '@/composables/useListMemory'
import { sessionCourt, couleurAnnonce, estAAnnoncer } from '@/utils/experiences'

const router = useRouter()
const loading = ref(false)
const items = ref([])
const search = ref('')
const filtre = ref('toutes')
const fSession = ref(null)

useListMemory('experiences', { search, filtre, fSession })

const TEMPO = {
  en_cours: { label: 'En cours', color: 'success' },
  a_venir: { label: 'À venir', color: 'primary' },
  passee: { label: 'Passée', color: 'grey' },
}

const headers = [
  { title: 'Participant·e', key: 'participant', sortable: true },
  { title: 'Expérience', key: 'intitule', sortable: false },
  { title: 'Période', key: 'debut', sortable: true },
  { title: 'Sessions', key: 'sessions', sortable: false },
  { title: 'Annonce à l’AS', key: 'annonce', sortable: true },
  { title: 'Pièces', key: 'pieces', sortable: false },
]

const fmt = (d) => d ? moment(d).format('DD.MM.YYYY') : ''

async function load() {
  loading.value = true
  try {
    const res = await apiFetch(`${API_BASE}/api/Stages/suivi`)
    if (res?.ok) items.value = await res.json()
  } finally {
    loading.value = false
  }
}
onMounted(load)

// Doublons probables : même personne, même entreprise, même métier, périodes qui se chevauchent.
const doublons = computed(() => {
  const ids = new Set()
  const list = items.value
  for (let i = 0; i < list.length; i++) {
    for (let j = i + 1; j < list.length; j++) {
      const a = list[i], b = list[j]
      if (a.stagiaireId !== b.stagiaireId || a.entrepriseId !== b.entrepriseId || a.metier !== b.metier) continue
      const finA = a.fin ? moment(a.fin) : moment('2999-01-01'), finB = b.fin ? moment(b.fin) : moment('2999-01-01')
      if (moment(a.debut).isSameOrBefore(finB, 'day') && moment(b.debut).isSameOrBefore(finA, 'day')) { ids.add(a.stageId); ids.add(b.stageId) }
    }
  }
  return ids
})

const sessionFiltreOptions = computed(() => [...new Set(items.value.flatMap(i => i.sessionsKeys || []))].sort().map(k => ({ value: k, title: sessionCourt(k) })))

const kpis = computed(() => [
  { key: 'incomplets', label: 'dossiers incomplets', icon: 'mdi-file-alert-outline', color: 'orange-darken-2', n: items.value.filter(i => i.piecesManquantes.length).length },
  { key: 'a_annoncer', label: 'à annoncer à l’AS', icon: 'mdi-bullhorn-outline', color: 'red', n: items.value.filter(i => estAAnnoncer(i.annonce)).length },
  { key: 'en_cours', label: 'en cours', icon: 'mdi-progress-clock', color: 'success', n: items.value.filter(i => i.temporalite === 'en_cours').length },
  { key: 'a_venir', label: 'à venir', icon: 'mdi-calendar-arrow-right', color: 'primary', n: items.value.filter(i => i.temporalite === 'a_venir').length },
  { key: 'doublons', label: 'doublons probables', icon: 'mdi-content-duplicate', color: 'purple', n: doublons.value.size },
])

// Tri : à annoncer et dossiers incomplets d'abord, puis les plus récentes.
const rows = computed(() => {
  let list = items.value
  if (['en_cours', 'a_venir', 'passee'].includes(filtre.value)) list = list.filter(i => i.temporalite === filtre.value)
  if (filtre.value === 'incomplets') list = list.filter(i => i.piecesManquantes.length)
  if (filtre.value === 'a_annoncer') list = list.filter(i => estAAnnoncer(i.annonce))
  if (filtre.value === 'doublons') list = list.filter(i => doublons.value.has(i.stageId))
  if (fSession.value) list = list.filter(i => (i.sessionsKeys || []).includes(fSession.value))
  if (search.value) list = list.filter(i => matchesSearch(search.value, i.participant, i.entreprise, i.metier, i.activite, i.nom, i.assistantSocialNom, i.assistantSocialEmail, i.annonce))
  const prio = (i) => (estAAnnoncer(i.annonce) ? 2 : 0) + (i.piecesManquantes.length ? 1 : 0)
  return [...list].sort((a, b) => prio(b) - prio(a) || new Date(b.debut) - new Date(a.debut))
})

const ouvrir = (item) => router.push({ name: 'Stage-Modifier', params: { id: item.stageId } })

// ─── Fusion ───
const fusion = ref({ ouvert: false, candidats: [], gardeId: null, erreur: '', enCours: false })
function ouvrirFusion(item) {
  const candidats = items.value.filter(i => doublons.value.has(i.stageId) && i.stagiaireId === item.stagiaireId
    && i.entrepriseId === item.entrepriseId && i.metier === item.metier)
  // Par défaut : garder la fiche la plus complète (le plus de fichiers, puis la plus ancienne).
  const garde = [...candidats].sort((a, b) => b.nbFichiers - a.nbFichiers || a.stageId - b.stageId)[0]
  fusion.value = { ouvert: true, candidats, gardeId: garde?.stageId, erreur: '', enCours: false }
}
async function fusionner() {
  const f = fusion.value
  f.enCours = true
  f.erreur = ''
  try {
    for (const c of f.candidats.filter(c => c.stageId !== f.gardeId)) {
      const res = await apiFetch(`${API_BASE}/api/Stages/${f.gardeId}/fusionner/${c.stageId}`, { method: 'POST' })
      if (!res?.ok) { f.erreur = res ? (await res.text()).replace(/^"|"$/g, '') : 'Session expirée.'; return }
    }
    f.ouvert = false
    await load()
  } finally {
    f.enCours = false
  }
}
</script>

<style scoped>
.kpis { display: grid; grid-template-columns: repeat(auto-fill, minmax(190px, 1fr)); gap: 12px; }
.kpi { display: flex; align-items: center; padding: 12px 16px; border-radius: 10px; background: #fff; border: 1px solid #E0E0E0; cursor: pointer; transition: border-color .15s; }
.kpi:hover { border-color: #90A4AE; }
.kpi--active { border-color: #1976D2; box-shadow: 0 0 0 2px rgba(25, 118, 210, .15); }
.kpi__value { font-size: 1.4rem; font-weight: 700; line-height: 1.1; }
.kpi__label { font-size: .8rem; color: #616161; }
.exp-table :deep(tbody tr) { cursor: pointer; }
</style>
