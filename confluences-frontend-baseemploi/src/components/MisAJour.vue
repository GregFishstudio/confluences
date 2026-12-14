<!-- « Mis à jour le … par … » : date et auteur·e de la dernière modification d'une fiche. -->
<template>
  <span v-if="le" class="text-caption text-grey mis-a-jour">
    Mis à jour le {{ date }}<template v-if="par"> par {{ par }}</template>
  </span>
</template>

<script setup>
import { computed } from 'vue'
import moment from 'moment'

const props = defineProps({
  le: { type: [String, Date], default: null },
  par: { type: String, default: null },
})

// Dates enregistrées en UTC par le serveur (sans fuseau) : converties en heure locale.
const date = computed(() => {
  const d = typeof props.le === 'string' && !/[zZ]|[+-]\d\d:?\d\d$/.test(props.le)
    ? moment.utc(props.le).local()
    : moment(props.le)
  return d.isValid() ? d.format('DD.MM.YYYY [à] HH:mm') : ''
})
</script>
