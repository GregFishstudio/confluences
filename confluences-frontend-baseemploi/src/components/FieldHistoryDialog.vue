<template>
  <v-tooltip :text="label ? `Historique — ${label}` : 'Historique'" location="top">
    <template #activator="{ props: tooltipProps }">
      <v-btn v-bind="tooltipProps" icon="mdi-history" size="small" variant="text" @click="open" />
    </template>
  </v-tooltip>

  <v-dialog v-model="dialog" :max-width="longText ? 720 : 520" scrollable>
    <v-card rounded="lg">
      <v-card-title class="py-4">Historique{{ label ? ` — ${label}` : '' }}</v-card-title>
      <v-divider />
      <v-card-text class="pt-4">
        <div v-if="loading" class="text-center pa-4">
          <v-progress-circular indeterminate color="primary" size="28" />
        </div>
        <div v-else-if="!entries.length" class="text-body-2 text-medium-emphasis">
          Aucun changement enregistré pour ce champ.
        </div>
        <div v-else>
          <div v-for="entry in entries" :key="entry.fieldChangeHistoryId" class="history-entry mb-3 pb-3">
            <div class="text-caption text-grey d-flex align-center">
              {{ formatDate(entry.changedAt) }}<span v-if="entry.changedByName">&nbsp;— par {{ entry.changedByName }}</span>
              <v-spacer />
              <!-- Entrée saisie par erreur : supprimable (sauf historique des Inscriptions) -->
              <v-btn
                v-if="deletable" icon="mdi-delete-outline" size="x-small" variant="text" color="error"
                title="Supprimer cette entrée (saisie par erreur)" :loading="deleting === entry.fieldChangeHistoryId"
                @click="remove(entry)"
              />
            </div>
            <div v-if="longText" class="text-body-2 version-text">{{ entry.newValue || '(vide)' }}</div>
            <div v-else class="text-body-2">
              <span class="text-medium-emphasis">{{ entry.oldValue || '(vide)' }}</span>
              <v-icon size="14" class="mx-1">mdi-arrow-right</v-icon>
              <span class="font-weight-medium">{{ entry.newValue || '(vide)' }}</span>
            </div>
          </div>
        </div>
      </v-card-text>
      <v-divider />
      <v-card-actions class="d-flex justify-end">
        <v-btn variant="text" color="grey" @click="dialog = false">Fermer</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<script setup>
import { ref } from 'vue'
import moment from 'moment/min/moment-with-locales'
import API_BASE, { apiFetch } from '@/services/api'

moment.locale('fr')

const props = defineProps({
  entityType: { type: String, required: true },
  entityId: { type: String, required: true },
  fieldName: { type: String, required: true },
  label: { type: String, default: '' },
  // Les entrées saisies par erreur peuvent être supprimées partout, sauf dans les Inscriptions.
  deletable: { type: Boolean, default: true },
  // Affichage d'un texte long (notes) : version complète plutôt que « avant → après ».
  longText: { type: Boolean, default: false },
})
const deleting = ref(null)
async function remove(entry) {
  if (!window.confirm('Supprimer définitivement cette entrée de l’historique ?')) return
  deleting.value = entry.fieldChangeHistoryId
  try {
    const res = await apiFetch(`${API_BASE}/api/FieldChangeHistories/${entry.fieldChangeHistoryId}`, { method: 'DELETE' })
    if (res?.ok) entries.value = entries.value.filter(e => e !== entry)
  } finally {
    deleting.value = null
  }
}

const dialog = ref(false)
const loading = ref(false)
const entries = ref([])

const formatDate = (d) => d ? moment(d).format('DD.MM.YYYY à HH:mm') : '—'

async function open() {
  dialog.value = true
  loading.value = true
  try {
    const params = new URLSearchParams({
      entityType: props.entityType,
      entityId: props.entityId,
      fieldName: props.fieldName,
    })
    const res = await apiFetch(`${API_BASE}/api/FieldChangeHistories?${params.toString()}`)
    if (res && res.ok) {
      entries.value = await res.json()
    }
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.history-entry { border-bottom: 1px solid #eee; }
.version-text { white-space: pre-wrap; background: #FAFAFA; border-radius: 6px; padding: 6px 8px; }
.history-entry:last-child { border-bottom: none; }
</style>
