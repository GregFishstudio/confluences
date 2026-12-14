<!--
  Champ « e-mail de l'AS » : on peut taper les initiales de l'AS (ex. « MD » pour Marie Dupont),
  son nom ou une partie de son e-mail ; l'adresse e-mail est reprise du carnet des AS. Une adresse
  absente du carnet peut toujours être saisie librement.
-->
<template>
  <v-combobox
    :model-value="modelValue" :items="items" item-title="label" item-value="email" :return-object="false"
    :custom-filter="filtre" :label="label" variant="outlined" density="compact" clearable
    :hint="hintTexte" persistent-hint v-bind="$attrs"
    @update:model-value="maj"
  >
    <template #item="{ props: p, item }">
      <v-list-item v-bind="p" :title="item.raw.nom" :subtitle="item.raw.email">
        <template #prepend><v-avatar size="28" color="primary" variant="tonal" class="text-caption">{{ item.raw.initiales }}</v-avatar></template>
      </v-list-item>
    </template>
  </v-combobox>
</template>

<script setup>
import { computed } from 'vue'
import { useAssistantsSociaux, nomAS, initialesAS, correspondAS, asParEmail } from '@/utils/assistantsSociaux'

const props = defineProps({
  modelValue: { type: String, default: null },
  label: { type: String, default: 'Assistant·e social·e (initiales, nom ou e-mail)' },
})
const emit = defineEmits(['update:modelValue'])
const assistants = useAssistantsSociaux()

const items = computed(() => assistants.value
  .filter(a => a.email && (a.actif !== false || (a.email || '').toLowerCase() === (props.modelValue || '').toLowerCase()))
  .map(a => ({ email: a.email, nom: nomAS(a) || a.email, initiales: initialesAS(a).toUpperCase(), label: a.email, raw: a })))

const filtre = (_, query, item) => correspondAS(item.raw.raw, query)

const hintTexte = computed(() => {
  const a = asParEmail(props.modelValue)
  return a ? `${nomAS(a)}${a.organisme ? ` · ${a.organisme}` : ''}` : 'Tapez les initiales de l’AS (ex. « MD ») pour retrouver son e-mail.'
})

// Une saisie libre peut être un objet (sélection) ou une chaîne : on garde l'e-mail seul.
const maj = (v) => emit('update:modelValue', typeof v === 'object' && v ? v.email : (v || null))
</script>
