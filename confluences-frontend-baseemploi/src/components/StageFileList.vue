<!--
  Fichiers à joindre d'une expérience professionnelle : contrat signé, attestation et rapport
  regroupés au même endroit (au lieu de cases à cocher séparées), plus les autres documents.
  Une pièce remise sur papier peut être marquée « reçue » sans fichier.
-->
<template>
  <v-card class="pa-4 elevation-2 rounded-lg" variant="outlined">
    <div class="d-flex align-center mb-3">
      <v-icon start color="primary">mdi-paperclip</v-icon>
      <span class="text-subtitle-1 font-weight-bold">Fichiers à joindre</span>
      <v-chip v-if="manquantes.length" size="small" color="orange-darken-2" variant="tonal" class="ml-3" prepend-icon="mdi-alert-outline">
        Manque : {{ manquantes.join(', ') }}
      </v-chip>
      <v-chip v-else size="small" color="success" variant="tonal" class="ml-3" prepend-icon="mdi-check">Dossier complet</v-chip>
    </div>

    <div v-if="!stage.stageId" class="text-caption text-medium-emphasis">Enregistrez d'abord l'expérience pour pouvoir joindre des fichiers.</div>

    <v-row v-else dense>
      <v-col v-for="slot in slots" :key="slot.categorie" cols="12" md="4">
        <div class="slot" :class="{ 'slot--ok': slotOk(slot), 'slot--manque': slotManque(slot) }">
          <div class="d-flex align-center mb-1">
            <v-icon size="18" class="mr-1" :color="slotOk(slot) ? 'success' : slotManque(slot) ? 'orange-darken-2' : 'grey'">
              {{ slotOk(slot) ? 'mdi-check-circle' : slotManque(slot) ? 'mdi-alert-circle-outline' : 'mdi-circle-outline' }}
            </v-icon>
            <span class="font-weight-bold text-body-2">{{ slot.label }}</span>
            <v-spacer />
            <CreateStageFile :stage-id="stage.stageId" :categorie="slot.categorie" />
          </div>
          <div class="text-caption text-medium-emphasis mb-1">{{ slot.aide }}</div>
          <v-checkbox
            v-if="slot.requisKey" v-model="stage[slot.requisKey]" :label="slot.requisLabel"
            density="compact" hide-details class="mt-n1"
          />
          <FileChip v-for="f in fichiers(slot.categorie)" :key="f.stageFileId" :file="f" @download="downloadFile" @delete="deleteStageFile" />
          <v-checkbox
            v-if="!fichiers(slot.categorie).length" v-model="stage[slot.recuKey]" :label="slot.recuLabel"
            density="compact" hide-details class="mt-n1"
          />
        </div>
      </v-col>
      <v-col cols="12">
        <div class="slot">
          <div class="d-flex align-center mb-1">
            <v-icon size="18" class="mr-1" color="grey">mdi-file-multiple-outline</v-icon>
            <span class="font-weight-bold text-body-2">Autres documents</span>
            <v-spacer />
            <CreateStageFile :stage-id="stage.stageId" categorie="Autre" />
          </div>
          <div v-if="!autres.length" class="text-caption text-medium-emphasis">Aucun autre document.</div>
          <div class="d-flex flex-wrap ga-2">
            <FileChip v-for="f in autres" :key="f.stageFileId" :file="f" @download="downloadFile" @delete="deleteStageFile" />
          </div>
        </div>
      </v-col>
    </v-row>
  </v-card>
</template>

<script setup>
import { computed, h } from 'vue'
import store from '@/store/index.js'
import NProgress from 'nprogress'
import CreateStageFile from '@/components/CreateStageFile.vue'
import { piecesManquantes } from '@/utils/experiences'

const props = defineProps({ stage: { type: Object, required: true } })

const slots = [
  { categorie: 'Contrat', label: 'Contrat signé', aide: 'Demandé dès l’enregistrement de l’expérience.', recuKey: 'hasContract', recuLabel: 'Contrat signé reçu (papier)' },
  { categorie: 'Attestation', label: 'Attestation', aide: 'Demandée à la clôture de l’expérience.', requisKey: 'attestation', requisLabel: 'Attestation requise', recuKey: 'attestationRecue', recuLabel: 'Attestation reçue (papier)' },
  { categorie: 'Rapport', label: 'Rapport', aide: 'Demandé à la clôture de l’expérience.', requisKey: 'rapport', requisLabel: 'Rapport requis', recuKey: 'rapportRecu', recuLabel: 'Rapport reçu (papier)' },
]
const CATS = slots.map(s => s.categorie)

const tous = computed(() => props.stage.stageFiles || [])
const fichiers = (cat) => tous.value.filter(f => (f.categorie || 'Autre') === cat)
const autres = computed(() => tous.value.filter(f => !CATS.includes(f.categorie)))
const manquantes = computed(() => piecesManquantes(props.stage))
const slotOk = (slot) => fichiers(slot.categorie).length > 0 || !!props.stage[slot.recuKey]
const slotManque = (slot) => manquantes.value.some(m => m.startsWith(slot.label.split(' ')[0]))

// Petit composant local : un fichier (téléchargement / suppression).
const FileChip = (p, { emit }) => h('div', { class: 'file-chip', onClick: () => emit('download', p.file.stageFileId) }, [
  h('i', { class: 'mdi mdi-file-document-outline file-chip__icon' }),
  h('span', { class: 'file-chip__name', title: p.file.fileName }, p.file.fileName),
  h('i', { class: 'mdi mdi-delete-outline file-chip__del', title: 'Supprimer', onClick: (e) => { e.stopPropagation(); emit('delete', p.file.stageFileId) } }),
])
FileChip.props = ['file']
FileChip.emits = ['download', 'delete']

function deleteStageFile(stageFileId) {
  const file = tous.value.find(f => f.stageFileId === stageFileId)
  if (!window.confirm(`Supprimer définitivement « ${file?.fileName || 'ce fichier'} » ?`)) return
  NProgress.start()
  store.dispatch('stageFile/deleteStageFile', { stageFileId })
    .then(() => store.dispatch('stage/deleteStageFile', stageFileId))
    .finally(() => NProgress.done())
}

function downloadFile(stageFileId) {
  store.dispatch('stageFile/fetchStageFile', stageFileId).then((response) => {
    let fileName = 'fichier'
    const cd = response.headers['content-disposition']
    const result = /filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/.exec(cd)
    if (result && result[1]) fileName = result[1].replace(/['"]/g, '')
    const url = window.URL.createObjectURL(new Blob([response.data], { type: response.headers['content-type'] }))
    const link = document.createElement('a')
    link.href = url
    link.download = fileName
    document.body.appendChild(link)
    link.click()
    link.remove()
  }).catch(() => {})
}
</script>

<style scoped>
.slot { border: 1px solid #E0E0E0; border-radius: 8px; padding: 10px 12px; height: 100%; background: #FAFAFA; }
.slot--ok { border-color: #A5D6A7; background: #F1F8F1; }
.slot--manque { border-color: #FFB74D; background: #FFF8EE; }
.slot :deep(.file-chip) { display: flex; align-items: center; gap: 6px; padding: 4px 8px; margin-top: 4px; border: 1px solid #E0E0E0; border-radius: 6px; background: #fff; cursor: pointer; font-size: 0.85rem; max-width: 100%; }
.slot :deep(.file-chip:hover) { border-color: #1976D2; }
.slot :deep(.file-chip__icon) { color: #1976D2; font-size: 18px; }
.slot :deep(.file-chip__name) { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; flex: 1; }
.slot :deep(.file-chip__del) { color: #E53935; font-size: 18px; }
</style>
