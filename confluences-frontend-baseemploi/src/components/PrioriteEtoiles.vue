<!-- Priorité d'une candidature affichée en étoiles (0 à 5 ; plus d'étoiles = plus prioritaire). -->
<template>
  <span v-if="valeur > 0" class="prio-etoiles" :title="`Priorité ${valeur} sur 5`" :aria-label="`Priorité ${valeur} sur 5`">
    <v-icon v-for="i in 5" :key="i" :icon="i <= valeur ? 'mdi-star' : 'mdi-star-outline'" :color="i <= valeur ? 'amber-darken-2' : 'grey-lighten-1'" :size="size" />
  </span>
</template>

<script setup>
import { computed } from 'vue'
const props = defineProps({ value: { type: Number, default: null }, size: { type: [String, Number], default: 'x-small' } })
const valeur = computed(() => Math.max(0, Math.min(5, props.value ?? 0)))
</script>

<style scoped>
.prio-etoiles { display: inline-flex; align-items: center; gap: 0; white-space: nowrap; vertical-align: middle; }
</style>
