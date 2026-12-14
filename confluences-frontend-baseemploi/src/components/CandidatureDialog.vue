<!--
  Création / modification d'une candidature — utilisé par l'onglet "Candidat·e·s" et par la vue
  d'une session (bouton "Nouveau·elle candidat·e", clic sur une ligne de candidat·e).
  La session visée est choisie parmi les sessions du calendrier de formation de la mesure.
-->
<template>
  <v-dialog :model-value="modelValue" max-width="980" scrollable persistent @keydown.esc="attemptClose">
    <v-card rounded="lg">
      <v-card-title class="py-4 d-flex align-center">
        <div>
          {{ form.candidatureId ? 'Modifier la candidature' : 'Nouvelle candidature' }}
          <div v-if="form.candidatureId" class="mis-a-jour-ligne">
            <MisAJour :le="form.updatedAt" :par="form.updatedByName" />
          </div>
        </div>
        <v-chip v-if="isDirty()" size="small" color="orange" variant="tonal" class="ml-3">Modifications non enregistrées</v-chip>
        <v-spacer />
        <v-btn v-if="form.candidatureId" icon="mdi-delete-outline" variant="text" color="error" title="Supprimer" @click="deleteDialog = true" />
        <v-btn icon="mdi-close" variant="text" title="Fermer" @click="attemptClose" />
      </v-card-title>
      <v-divider />
      <!-- Hors de la zone qui défile : toujours visible, même en bas d'un long formulaire. -->
      <v-alert v-if="error" type="error" variant="flat" density="compact" rounded="0" closable @click:close="error = ''">
        {{ error }}
      </v-alert>
      <v-card-text class="pt-4">
        <!-- Ancien·ne participant·e (retour, changement de mesure) : reprend ses données de la
             base au lieu de tout ressaisir, et lie la candidature à sa fiche (nécessaire pour
             l'inscrire ensuite dans une session). -->
        <div class="reprise-box pa-3 mb-4">
          <v-autocomplete
            :model-value="form.participantId" :items="participantItems" item-title="label" item-value="id"
            label="Ancien·ne participant·e ? Rechercher dans la liste des participant·e·s"
            prepend-inner-icon="mdi-account-search-outline" variant="outlined" density="compact" clearable
            :loading="participantsLoading || reprenant" bg-color="white"
            :custom-filter="(_, query, item) => matchesSearch(query, item.raw.label)"
            :hint="form.participantId
              ? 'Données reprises de sa fiche participant — vous pouvez les compléter ci-dessous.'
              : 'Laisser vide pour une nouvelle personne.'"
            persistent-hint
            @update:model-value="reprendreParticipant"
          />
        </div>

        <div v-if="isNew" class="text-caption text-medium-emphasis mb-2">Les champs marqués * sont obligatoires.</div>

        <div class="text-subtitle-2 font-weight-bold mb-2 text-primary">Demande</div>
        <v-row dense>
          <v-col cols="6" md="3">
            <v-text-field v-model="form.dateDemande" type="date" :label="req('Date de la demande')" variant="outlined" density="compact" :error="isMissing('dateDemande')" />
          </v-col>
          <v-col cols="6" md="3">
            <v-select
              v-model="form.statut" :items="STATUTS_CANDIDATURE" :label="req('Statut')" variant="outlined" density="compact" clearable :error="isMissing('statut')"
              :hint="statutDepuisTexte" persistent-hint
            />
          </v-col>
          <v-col cols="6" md="2">
            <v-select v-model="form.mesureVisee" :items="MESURES" :label="req('Mesure')" variant="outlined" density="compact" clearable :error="isMissing('mesureVisee')" />
          </v-col>
          <v-col cols="6" md="4">
            <v-select
              v-model="form.sessionsVisees" :items="sessionItems" item-title="title" item-value="key"
              :label="req('Sessions visées')" variant="outlined" density="compact" clearable multiple chips closable-chips
              :error="isMissing('session')"
              :disabled="!form.mesureVisee" persistent-hint
              :hint="form.mesureVisee ? 'Plusieurs sessions possibles : la candidature apparaît dans chacune' : 'Choisir d\'abord la mesure'"
            >
              <template #chip="{ item, props: p }">
                <v-chip v-bind="p" size="small">{{ item.raw.short }}</v-chip>
              </template>
            </v-select>
          </v-col>
          <v-col cols="6" md="2">
            <div class="text-caption text-medium-emphasis">Priorité</div>
            <v-rating
              v-model="form.priorite" :length="5" density="compact" color="amber-darken-2" active-color="amber-darken-2"
              empty-icon="mdi-star-outline" full-icon="mdi-star" clearable hover size="small"
              title="Plus d'étoiles = plus prioritaire (cliquer à nouveau sur l'étoile pour effacer)"
            />
          </v-col>
        </v-row>

        <!-- Motif du contact avec l'AS : saisi à chaque passage en « AS à contacter » ; en « Attente du
             retour AS », le motif précédent est simplement rappelé (rien n'est exigé). -->
        <div v-if="STATUTS_SUIVI_AS.includes(form.statut)" class="motif-box pa-3 mb-4">
          <div class="d-flex align-center flex-wrap ga-2 mb-2">
            <v-icon size="small" color="deep-orange-darken-2">mdi-account-question-outline</v-icon>
            <span class="text-subtitle-2 font-weight-bold">Motif du contact avec l'AS</span>
            <v-spacer />
            <v-btn
              v-if="!statutChange && STATUTS_AVEC_MOTIF.includes(form.statut)" size="small" variant="tonal" color="deep-orange-darken-2"
              :prepend-icon="nouveauContact ? 'mdi-close' : 'mdi-plus'" @click="toggleNouveauContact"
            >
              {{ nouveauContact ? 'Annuler le nouveau contact' : 'Nouveau contact avec l’AS' }}
            </v-btn>
          </div>
          <div v-if="!motifRequis && derniereSaisie?.motif" class="text-body-2 mb-1">
            Dernier motif : <b>{{ derniereSaisie.motif }}</b>
            <span class="text-medium-emphasis"> · {{ formatDateTime(derniereSaisie.changedAt) }}<span v-if="derniereSaisie.par"> · {{ derniereSaisie.par }}</span></span>
            <div v-if="derniereSaisie.commentaire" class="text-body-2 text-medium-emphasis">{{ derniereSaisie.commentaire }}</div>
          </div>
          <div v-else-if="!motifRequis" class="text-caption text-medium-emphasis">Aucun motif enregistré.</div>
          <div v-if="form.statut === 'Attente du retour AS' && statutChange" class="text-caption text-medium-emphasis">
            Aucun nouveau motif à saisir : la demande a été transmise à l'AS. La date et votre nom seront enregistrés.
          </div>
          <v-row v-if="motifRequis" dense>
            <v-col cols="12" md="5">
              <v-select
                v-model="form.motifStatut" :items="MOTIFS_CONTACT_AS" label="Motif *" variant="outlined" density="compact"
                bg-color="white" :error="isMissing('motifStatut')" hide-details="auto"
              />
            </v-col>
            <v-col cols="12" md="7">
              <v-textarea
                v-model="form.commentaireStatut" :label="commentaireRequis ? 'Commentaire : motif et démarche *' : 'Commentaire : motif et démarche'"
                rows="1" auto-grow variant="outlined" density="compact" bg-color="white" :error="isMissing('commentaireStatut')"
                :hint="commentaireHint" persistent-hint
              />
            </v-col>
          </v-row>
        </div>

        <!-- Statut "AS à contacter" : remarques datées, conservées en historique -->
        <div v-if="form.statut === 'AS à contacter' || threads.as_a_contacter.length" class="status-box pa-3 mb-4">
          <div class="d-flex align-center mb-2 text-subtitle-2 font-weight-bold text-red-darken-2">
            <v-icon size="small" class="mr-2" color="red-darken-2">mdi-phone-alert-outline</v-icon>
            AS à contacter — remarques
          </div>
          <CommentThread
              :deletable="false"
            v-if="form.candidatureId"
            :comments="threads.as_a_contacter" id-key="candidatureCommentId" title="Historique"
            empty-text="Aucune remarque : précisez pourquoi l'AS doit être contacté·e." input-label="Nouvelle remarque (datée automatiquement)"
            @submit="(t) => addComment('as_a_contacter', t)" @delete="deleteComment"
          />
          <v-textarea
            v-else v-model="pending.as_a_contacter" label="Remarque (datée et signée à l'enregistrement)"
            rows="2" auto-grow variant="outlined" density="compact" bg-color="white" hide-details
          />
        </div>

        <div class="text-subtitle-2 font-weight-bold mb-2 mt-2 text-primary">Bénéficiaire</div>
        <v-row dense>
          <v-col cols="4" md="2"><v-select v-model="form.civilite" :items="CIVILITES" :label="req('Civilité')" variant="outlined" density="compact" clearable :error="isMissing('civilite')" /></v-col>
          <v-col cols="8" md="4"><v-text-field v-model="form.nom" label="Nom *" variant="outlined" density="compact" :error="isMissing('nom')" :rules="[limite('nom')]" /></v-col>
          <v-col cols="6" md="3"><v-text-field v-model="form.prenom" :label="req('Prénom')" variant="outlined" density="compact" :error="isMissing('prenom')" :rules="[limite('prenom')]" /></v-col>
          <v-col cols="6" md="3">
            <DateTextField v-model="form.dateNaissance" :label="evalReq('Date de naissance')" variant="outlined" density="compact" :error="isMissing('dateNaissance')" />
          </v-col>
          <v-col cols="12" md="6"><v-textarea v-model="form.adresse" :label="responsableFormation ? evalReq('Adresse') : 'Adresse'" rows="1" auto-grow variant="outlined" density="compact" :error="isMissing('adresse')" /></v-col>
          <v-col cols="6" md="3"><v-text-field
              v-model="form.telephone" :label="req('Téléphone')" variant="outlined" density="compact" :error="isMissing('telephone')"
              :rules="[limite('telephone')]" hint="Précision possible : 079 123 45 67 (mari)" persistent-hint
            /></v-col>
          <v-col cols="6" md="3"><v-text-field v-model="form.email" :label="req('Email')" variant="outlined" density="compact" :error="isMissing('email')" :rules="[limite('email')]" /></v-col>
          <v-col cols="6" md="3"><v-text-field v-model="form.origine" :label="evalReq('Pays d\'origine')" variant="outlined" density="compact" :error="isMissing('origine')" :rules="[limite('origine')]" /></v-col>
          <v-col cols="6" md="3"><v-select v-model="form.mandant" :items="MANDANTS" :label="req('Mandant')" variant="outlined" density="compact" clearable :error="isMissing('mandant')" /></v-col>
        </v-row>

        <div class="text-subtitle-2 font-weight-bold mb-2 mt-2 text-primary">Assistant·e social·e</div>
        <v-row dense>
          <v-col cols="12" md="6" class="d-flex ga-1">
            <v-autocomplete
              v-model="form.assistantSocialId" :items="asItems" item-title="label" item-value="id"
              :label="req('AS')" variant="outlined" density="compact" clearable class="flex-grow-1" :error="isMissing('assistantSocialId')"
            />
            <v-btn icon="mdi-account-plus-outline" variant="text" title="Nouvel·le AS" @click="asDialog = true" />
          </v-col>
          <v-col cols="12">
            <CommentThread
              :deletable="false"
              v-if="form.candidatureId"
              :comments="threads.as" id-key="candidatureCommentId" title="Remarques AS" hide-author
              empty-text="Aucune remarque pour le moment." input-label="Ajouter une remarque (datée automatiquement)"
              @submit="(t) => addComment('as', t)" @delete="deleteComment"
            />
            <v-textarea
              v-else v-model="pending.as" label="Première remarque AS (datée et signée à l'enregistrement)"
              rows="2" auto-grow variant="outlined" density="compact"
            />
          </v-col>
        </v-row>

        <div class="text-subtitle-2 font-weight-bold mb-2 mt-4 text-primary">Responsable de formation</div>
        <v-row dense>
          <v-col cols="12" md="6"><v-textarea v-model="form.notesRdv" label="Notes rdv (propositions, suivi)" rows="2" auto-grow variant="outlined" density="compact" /></v-col>
          <v-col cols="12" md="6">
            <DateTextField
              v-model="form.dateEvaluation" :label="hasEvaluation ? 'Date de l’évaluation *' : 'Date de l’évaluation'"
              variant="outlined" density="compact" :error="isMissing('dateEvaluation')"
              hint="À renseigner avant de rédiger l'évaluation." persistent-hint class="mb-2"
            />
            <v-textarea
              v-model="form.evaluationNiveau" label="Évaluation du niveau de français" rows="2" auto-grow variant="outlined" density="compact"
              :disabled="!form.dateEvaluation && !hasEvaluation" :hint="!form.dateEvaluation ? 'Saisissez d’abord la date de l’évaluation.' : (form.statut === 'À évaluer' || !form.statut ? 'Le statut passera à « Évalué·e » à l’enregistrement.' : '')" persistent-hint
            />
          </v-col>
          <v-col cols="12">
            <v-textarea
              v-model="form.remarquesGenerales" label="Remarques faites lors de l'évaluation" rows="2" auto-grow
              variant="outlined" density="compact" hide-details
            />
          </v-col>
        </v-row>

        <!-- Une évaluation saisie rend obligatoires la date de naissance et le pays d'origine -->
        <v-alert v-if="evaluationMissing.length" type="warning" variant="tonal" density="compact" class="mb-4" icon="mdi-account-alert-outline">
          <div class="font-weight-bold mb-2">Pour enregistrer l'évaluation, complétez aussi :</div>
          <div v-if="!form.dateEvaluation" class="mb-2">· la date de l'évaluation (ci-dessus)</div>
          <v-row dense>
            <v-col v-if="!form.prenom?.trim()" cols="12" md="6">
              <v-text-field v-model="form.prenom" label="Prénom *" variant="outlined" density="compact" bg-color="white" hide-details />
            </v-col>
            <v-col v-if="!form.dateNaissance" cols="12" md="6">
              <DateTextField v-model="form.dateNaissance" label="Date de naissance *" variant="outlined" density="compact" bg-color="white" hide-details="auto" />
            </v-col>
            <v-col v-if="responsableFormation && !form.adresse?.trim()" cols="12" md="6">
              <v-text-field v-model="form.adresse" label="Adresse *" variant="outlined" density="compact" bg-color="white" hide-details />
            </v-col>
            <v-col v-if="!form.origine?.trim()" cols="12" md="6">
              <v-text-field v-model="form.origine" label="Pays d'origine *" variant="outlined" density="compact" bg-color="white" hide-details />
            </v-col>
          </v-row>
        </v-alert>

        <!-- Remarques internes : jamais affichées dans les tableaux ni transmises -->
        <div class="internal-box pa-3 mt-2 mb-4">
          <div class="d-flex align-center mb-2 text-subtitle-2 font-weight-bold">
            <v-icon size="small" class="mr-2">mdi-lock-outline</v-icon>
            Pour nous — remarques internes
          </div>
          <div class="text-caption text-medium-emphasis mb-2">Non officielles : visibles seulement dans ce formulaire, jamais dans les tableaux.</div>
          <v-textarea v-model="form.remarquesPedagogiques" rows="2" auto-grow variant="outlined" density="compact" hide-details bg-color="white" />
        </div>

        <div class="text-subtitle-2 font-weight-bold mb-2 text-primary">Administration</div>
        <v-row dense>
          <v-col cols="12" class="d-flex flex-wrap ga-4">
            <v-switch v-model="form.inscriptionConfirmee" label="Inscription confirmée" color="success" hide-details density="compact" class="flex-grow-0" />
            <v-switch v-model="form.contratMaori" label="Contrat Maori" color="red" hide-details density="compact" class="flex-grow-0" />
            <div class="d-flex align-center flex-wrap">
              <v-switch v-model="form.asInformePasDePlace" :label="PAS_DE_PLACE" color="brown" hide-details density="compact" class="flex-grow-0" />
              <span v-if="form.asInformePasDePlace" class="text-caption text-medium-emphasis ml-2">
                {{ form.asInformePasDePlaceLe ? `le ${moment.utc(form.asInformePasDePlaceLe).local().format('DD.MM.YYYY')}${form.asInformePasDePlacePar ? ` · ${form.asInformePasDePlacePar}` : ''}` : "date ajoutée à l'enregistrement" }}
              </span>
            </div>
          </v-col>
          <v-col cols="12">
            <v-textarea
              v-model="form.remarquesAdministratives" label="Remarques administratives" rows="2" auto-grow
              variant="outlined" density="compact" hide-details
            />
          </v-col>
        </v-row>

        <!-- Télécours : équipement et contrat -->
        <template v-if="form.mesureVisee === 'Télécours'">
          <div class="text-subtitle-2 font-weight-bold mb-2 mt-2 text-primary">Télécours</div>
          <v-row dense>
            <v-col cols="12" md="5">
              <v-select
                v-model="form.equipementInformatique" :items="EQUIPEMENTS_TELECOURS" label="Dispose d'une tablette ou d'un ordinateur"
                variant="outlined" density="compact" clearable hide-details
              />
            </v-col>
            <v-col cols="12" md="7" class="d-flex flex-wrap ga-4">
              <v-checkbox v-model="form.contratRemis" label="Contrat remis" color="primary" hide-details density="compact" class="flex-grow-0" />
              <v-checkbox v-model="form.contratSigne" label="Contrat signé" color="success" hide-details density="compact" class="flex-grow-0" />
            </v-col>
          </v-row>
        </template>

        <template v-if="historique.length">
          <div class="text-subtitle-2 font-weight-bold mb-2 mt-4 text-primary">Historique des statuts</div>
          <v-table density="compact" class="historique-statuts">
            <thead>
              <tr><th>Date</th><th>Par</th><th>Statut</th><th>Motif · commentaire</th></tr>
            </thead>
            <tbody>
              <tr v-for="h in historique" :key="h.candidatureStatutChangeId">
                <td class="text-no-wrap">{{ formatDateTime(h.changedAt) }}</td>
                <td>{{ h.par || '—' }}</td>
                <td>
                  <span v-if="h.ancienStatut && h.ancienStatut !== h.statut" class="text-medium-emphasis">{{ h.ancienStatut }} → </span>
                  <b>{{ h.statut || 'Sans statut' }}</b>
                </td>
                <td>
                  <span v-if="h.motif" class="font-weight-medium">{{ h.motif }}</span>
                  <span v-if="h.motif && h.commentaire"> — </span>
                  <span v-if="h.commentaire">{{ h.commentaire }}</span>
                </td>
              </tr>
            </tbody>
          </v-table>
        </template>
      </v-card-text>
      <v-divider />
      <v-card-actions class="d-flex justify-end">
        <v-btn variant="text" color="grey" @click="attemptClose">Annuler</v-btn>
        <!-- Une seule étape : enregistrer la candidature et inscrire la personne dans la session
             visée, sans passer par l'onglet « Participant·e·s ». -->
        <v-btn
          v-if="peutInscrireDirectement" color="success" variant="tonal" :loading="saving" prepend-icon="mdi-account-check-outline"
          :title="`Enregistre puis inscrit dans ${sessionAInscrireLabel}`" @click="save({ inscrire: true })"
        >
          Enregistrer et inscrire ({{ sessionAInscrireLabel }})
        </v-btn>
        <v-btn color="primary" :loading="saving" @click="save()">Enregistrer</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>

  <v-dialog v-model="deleteDialog" max-width="420">
    <v-card rounded="lg">
      <v-card-title class="py-4">Supprimer cette candidature ?</v-card-title>
      <v-card-text>{{ form.civilite }} {{ form.nom }} {{ form.prenom }} — cette action est définitive. Pour garder l'historique, préférez le statut « Retiré-e ».</v-card-text>
      <v-card-actions class="d-flex justify-end">
        <v-btn variant="text" color="grey" @click="deleteDialog = false">Annuler</v-btn>
        <v-btn color="error" @click="confirmDelete">Supprimer</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>

  <AssistantSocialDialog v-model="asDialog" @saved="onAsCreated" />
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import moment from 'moment/min/moment-with-locales'
import API_BASE, { apiFetch } from '@/services/api'
import AssistantSocialDialog from '@/components/AssistantSocialDialog.vue'
import CommentThread from '@/components/CommentThread.vue'
import DateTextField from '@/components/DateTextField.vue'
import MisAJour from '@/components/MisAJour.vue'
import { matchesSearch, normalizeSearch } from '@/utils/search'
import { useStore } from 'vuex'
import { useAuthStore } from '@/store/auth'
import { useUnsavedGuard, confirmDiscard } from '@/composables/useUnsavedGuard'
import {
  STATUTS_CANDIDATURE, MESURES, MANDANTS, CIVILITES,
  asLabel, readApiError, sessionsDuGroupe, groupeCandidature, mesureDuStatut,
  STATUTS_AVEC_MOTIF, STATUTS_SUIVI_AS, MOTIFS_CONTACT_AS, MOTIFS_JOIGNABILITE, commentaireMotifObligatoire,
  estResponsableFormation, EQUIPEMENTS_TELECOURS, LIMITES_CANDIDATURE, tropLong, PAS_DE_PLACE,
} from '@/utils/inscriptionOptions'

const props = defineProps({
  modelValue: { type: Boolean, default: false },
  // Candidature existante (au moins { candidatureId }) ou null pour une nouvelle.
  candidature: { type: Object, default: null },
  // Valeurs pré-remplies d'une nouvelle candidature (ex. mesure + session depuis la vue session).
  defaults: { type: Object, default: () => ({}) },
  assistants: { type: Array, required: true },
  calendarSessions: { type: Array, default: () => [] },
})
const emit = defineEmits(['update:modelValue', 'saved', 'assistants-changed'])
const store = useStore()
const authStore = useAuthStore()
const responsableFormation = computed(() => estResponsableFormation(authStore.user?.profile))

const form = ref({})
const saving = ref(false)
const error = ref('')
const deleteDialog = ref(false)
const asDialog = ref(false)
const triedSave = ref(false)

// Fils de remarques datées : "as" (Remarques AS), "as_a_contacter", "transmission".
const KINDS = ['as', 'as_a_contacter', 'transmission']
const threads = ref({ as: [], as_a_contacter: [], transmission: [] })
// Nouvelle candidature : premières remarques, publiées dans leur fil après la création.
const pending = ref({ as: '', as_a_contacter: '', transmission: '' })

const participants = ref([])
const participantsLoading = ref(false)

const isNew = computed(() => !form.value.candidatureId)

// ─── Statut : historique, motif du contact AS ───
// Statut au chargement : un changement de statut est daté et signé par l'API, avec un motif pour
// « AS à contacter » / « Attente du retour AS ». Un nouveau contact peut aussi être saisi sans
// changer de statut.
const statutInitial = ref(null)
const historique = ref([])
const nouveauContact = ref(false)
const statutChange = computed(() => (form.value.statut || null) !== (statutInitial.value || null))
const motifRequis = computed(() => STATUTS_AVEC_MOTIF.includes(form.value.statut) && (statutChange.value || nouveauContact.value))
const commentaireRequis = computed(() => motifRequis.value && commentaireMotifObligatoire(form.value.motifStatut, historique.value))
const commentaireHint = computed(() => {
  const m = form.value.motifStatut
  if (!m) return 'Choisissez d’abord le motif.'
  if (commentaireRequis.value) {
    return MOTIFS_JOIGNABILITE.includes(m) ? 'Obligatoire : ce n’est pas le premier problème de téléphone.' : 'Obligatoire pour ce motif.'
  }
  return 'Facultatif pour ce motif.'
})
// Dernière saisie du statut actuel (pour l'afficher sans le modifier). En suivi AS (« AS à
// contacter » / « Attente du retour AS ») : le dernier motif saisi, conservé pendant l'attente.
const derniereSaisie = computed(() => STATUTS_SUIVI_AS.includes(form.value.statut)
  ? historique.value.find(h => h.motif) || null
  : historique.value.find(h => h.statut === form.value.statut) || null)
const derniereSaisieStatut = computed(() => historique.value.find(h => h.statut === form.value.statut) || null)
const statutDepuisTexte = computed(() => {
  if (statutChange.value) return 'Le changement sera daté et signé à l’enregistrement.'
  const h = derniereSaisieStatut.value
  return h ? `Depuis le ${formatDateTime(h.changedAt)}${h.par ? ` · ${h.par}` : ''}` : ''
})
function toggleNouveauContact() {
  nouveauContact.value = !nouveauContact.value
  if (!nouveauContact.value) { form.value.motifStatut = null; form.value.commentaireStatut = null }
}
// Le motif saisi pour un statut ne vaut plus si l'on choisit un autre statut.
watch(() => form.value.statut, () => {
  if (!motifRequis.value) { form.value.motifStatut = null; form.value.commentaireStatut = null }
})

const asItems = computed(() => props.assistants
  .filter(a => a.actif || a.assistantSocialId === form.value.assistantSocialId)
  .map(a => ({ id: a.assistantSocialId, label: asLabel(a) })))
const participantItems = computed(() => participants.value.map(p => ({ id: p.id, label: `${p.nom} ${p.prenom}` })))

// Sessions proposées : celles de la mesure pas encore terminées (+ celle déjà choisie), avec
// toujours au moins les trois prochaines sessions après la session en cours.
const sessionItems = computed(() => {
  const groupe = groupeCandidature(form.value.mesureVisee, form.value.statut)
  if (!groupe) return []
  const today = new Date()
  return sessionsDuGroupe(props.calendarSessions, groupe, { minAVenir: 3 })
    .filter(s => s.planned || !s.end || s.end >= today || (form.value.sessionsVisees || []).includes(s.key))
    .map(s => ({ key: s.key, title: `${s.label} (${s.dates})`, short: `S${s.number} ${s.year}` }))
})

// Ancienne session visée unique (année + numéro) → liste.
const sessionsDe = (c) => c?.sessionsVisees?.length ? [...c.sessionsVisees]
  : (c?.anneeVisee && c?.sessionNumberVisee) ? [`${c.anneeVisee}-${c.sessionNumberVisee}`] : []

// ─── Champs obligatoires ───
// À la création : tous les champs de "Demande" sauf la priorité, tous ceux de "Bénéficiaire"
// sauf pays d'origine et date de naissance, et l'AS. Dès qu'une évaluation est saisie (création
// ou modification) : date de naissance et pays d'origine.
const blank = (v) => v === null || v === undefined || String(v).trim() === ''
const REQUIRED_AT_CREATION = [
  { key: 'dateDemande', label: 'date de la demande' },
  { key: 'statut', label: 'statut' },
  { key: 'mesureVisee', label: 'mesure' },
  { key: 'session', label: 'session visée', value: () => (form.value.sessionsVisees || []).join(',') },
  { key: 'civilite', label: 'civilité' },
  { key: 'nom', label: 'nom' },
  { key: 'prenom', label: 'prénom' },
  { key: 'telephone', label: 'téléphone' },
  { key: 'email', label: 'email' },
  { key: 'mandant', label: 'mandant' },
  { key: 'assistantSocialId', label: 'AS' },
]
const hasEvaluation = computed(() => !blank(form.value.evaluationNiveau))
const evaluationMissing = computed(() => !hasEvaluation.value ? [] : [
  { key: 'dateEvaluation', label: "date de l'évaluation" },
  { key: 'prenom', label: 'prénom' },
  { key: 'dateNaissance', label: 'date de naissance' },
  { key: 'origine', label: "pays d'origine" },
  // Adresse : exigée seulement pour la responsable de formation, à l'enregistrement de
  // l'évaluation — les autres utilisatrices peuvent enregistrer sans adresse.
  ...(responsableFormation.value ? [{ key: 'adresse', label: 'adresse' }] : []),
].filter(f => blank(form.value[f.key])))

const missingFields = computed(() => {
  const rules = isNew.value ? REQUIRED_AT_CREATION : [{ key: 'nom', label: 'nom' }]
  const missing = rules.filter(f => blank(f.value ? f.value() : form.value[f.key]))
  const motif = !motifRequis.value ? [] : [
    { key: 'motifStatut', label: 'motif du contact avec l’AS' },
    ...(commentaireRequis.value ? [{ key: 'commentaireStatut', label: 'commentaire sur le motif' }] : []),
  ].filter(f => blank(form.value[f.key]))
  // Prénom : une seule fois, même s'il manque à la création et pour l'évaluation.
  return [...missing, ...evaluationMissing.value.filter(f => !missing.some(m => m.key === f.key)), ...motif]
})
const isMissing = (key) => triedSave.value && missingFields.value.some(f => f.key === key)

// Champs trop longs pour la base : expliqué sous le champ dès la saisie, et l'enregistrement
// est bloqué avec la raison (au lieu d'une erreur du serveur sans explication).
const messageTropLong = (key) => {
  const l = LIMITES_CANDIDATURE[key]
  const v = form.value[key]
  if (!l || !tropLong(v, l.max)) return null
  const conseil = key === 'telephone' ? ' Gardez le numéro et une courte précision ; une remarque plus longue va dans les remarques.' : ''
  return `${l.label} trop long : ${v.trim().length} caractères, ${l.max} au maximum.${conseil}`
}
const limite = (key) => () => messageTropLong(key) || true
const tooLongMessages = computed(() => Object.keys(LIMITES_CANDIDATURE).map(messageTropLong).filter(Boolean))
const req = (label) => isNew.value ? `${label} *` : label
const evalReq = (label) => hasEvaluation.value ? `${label} *` : label
const formatDateTime = (d) => d ? moment(d).format('DD.MM.YYYY') : ''

// ─── Modifications non enregistrées ───
const snapshot = ref('')
const serialize = () => JSON.stringify({ form: form.value, pending: pending.value })
const isDirty = () => props.modelValue && !!snapshot.value && serialize() !== snapshot.value
useUnsavedGuard(isDirty)

function close() {
  snapshot.value = ''
  emit('update:modelValue', false)
}

function attemptClose() {
  if (!isDirty() || confirmDiscard()) close()
}

const toInputDate = (d) => d ? moment(d).format('YYYY-MM-DD') : null

// "En attente A1/A2 F&I" ou "… Télécours" : la mesure suit le statut choisi.
watch(() => form.value.statut, (statut) => {
  const mesure = mesureDuStatut(statut)
  if (mesure && form.value.mesureVisee !== mesure) form.value.mesureVisee = mesure
})
// …et inversement : changer de mesure garde le niveau de liste d'attente (A1 / A2).
watch(() => form.value.mesureVisee, (mesure) => {
  const niveau = (form.value.statut || '').match(/^En attente (A[12]) /)?.[1]
  if (niveau && (mesure === 'F&I' || mesure === 'Télécours')) form.value.statut = `En attente ${niveau} ${mesure}`
})

watch(() => props.modelValue, async (open) => {
  if (!open) return
  error.value = ''
  triedSave.value = false
  snapshot.value = ''
  historique.value = []
  statutInitial.value = null
  nouveauContact.value = false
  loadParticipants()
  threads.value = { as: [], as_a_contacter: [], transmission: [] }
  pending.value = { as: '', as_a_contacter: '', transmission: '' }
  if (props.candidature?.candidatureId) {
    const res = await apiFetch(`${API_BASE}/api/Candidatures/${props.candidature.candidatureId}`)
    const c = res?.ok ? await res.json() : props.candidature
    const { historiqueStatuts, statutDepuis, statutPar, motifStatut, commentaireStatut, ...donnees } = c
    historique.value = historiqueStatuts || []
    statutInitial.value = c.statut || null
    // motifStatut / commentaireStatut du formulaire = nouvelle saisie (vides au chargement).
    form.value = { ...donnees, motifStatut: null, commentaireStatut: null, sessionsVisees: sessionsDe(c), dateDemande: toInputDate(c.dateDemande), dateNaissance: toInputDate(c.dateNaissance), dateEvaluation: toInputDate(c.dateEvaluation) }
    KINDS.forEach(loadThread)
  } else {
    form.value = {
      dateDemande: moment().format('YYYY-MM-DD'), statut: 'À évaluer', nom: '', inscriptionConfirmee: false, contratMaori: false, contratRemis: false, contratSigne: false, equipementInformatique: null, asInformePasDePlace: false, remarquesAdministratives: '',
      motifStatut: null, commentaireStatut: null,
      ...props.defaults,
      sessionsVisees: sessionsDe(props.defaults),
    }
  }
  snapshot.value = serialize()
})

// Reprend les données de la fiche participant (identité, coordonnées, mandant, AS, Maori).
const reprenant = ref(false)
async function reprendreParticipant(id) {
  form.value.participantId = id || null
  if (!id) return
  reprenant.value = true
  try {
    const res = await apiFetch(`${API_BASE}/api/ApplicationUsers/${id}`)
    if (!res?.ok) return
    const u = await res.json()
    const set = (key, value) => { if (value !== null && value !== undefined && value !== '') form.value[key] = value }
    const genre = (u.gender?.genderName || '').toLowerCase()
    set('civilite', genre.startsWith('f') ? 'Madame' : genre.startsWith('h') ? 'Monsieur' : null)
    set('prenom', u.firstname)
    set('nom', u.lastName)
    if (u.birthday && moment(u.birthday).year() > 1900) set('dateNaissance', toInputDate(u.birthday))
    set('adresse', u.adresse)
    set('telephone', u.phoneNumber)
    set('email', u.email)
    set('origine', u.nationality)
    set('mandant', u.beneficiaireDe)
    if (u.contratMaori) form.value.contratMaori = true
    const as = props.assistants.find(a => a.email.toLowerCase() === (u.assistantSocialEmail || '').toLowerCase())
    if (as) form.value.assistantSocialId = as.assistantSocialId
  } finally {
    reprenant.value = false
  }
}

async function loadParticipants() {
  if (participants.value.length) return
  participantsLoading.value = true
  try {
    const res = await apiFetch(`${API_BASE}/api/Users`)
    if (res?.ok) participants.value = (await res.json()).sort((a, b) => (a.nom || '').localeCompare(b.nom || '', 'fr'))
  } finally {
    participantsLoading.value = false
  }
}

// ─── Inscription directe depuis la candidature ───
const sessionAInscrire = computed(() => (form.value.sessionsVisees || [])[0] || null)
const sessionAInscrireLabel = computed(() => {
  if (!sessionAInscrire.value) return ''
  const [y, n] = sessionAInscrire.value.split('-')
  return `S${n} ${y}`
})
const peutInscrireDirectement = computed(() => !!sessionAInscrire.value && !!groupeCandidature(form.value.mesureVisee, form.value.statut)
  && !['Inscrit-e', 'Retiré-e'].includes(form.value.statut))
const NOM_CLASSE = { fi_a1: 'F&I A1', fi_a2: 'F&I A2', telecours: 'Télécours A1' }

async function inscrireDansSession(candidatureId) {
  const res = await apiFetch(`${API_BASE}/api/SchoolClassRooms`)
  const classes = res?.ok ? (await res.json()).filter(c => !c.isArchived) : []
  const groupe = groupeCandidature(form.value.mesureVisee, form.value.statut)
  const nom = groupe === 'telecours' && /A2/.test(form.value.statut || '') ? 'Télécours A2' : NOM_CLASSE[groupe]
  const classe = classes.find(c => c.schoolClassRoomName === nom)
    || classes.find(c => groupe === 'telecours' ? /t[ée]l[ée]cours/i.test(c.schoolClassRoomName) : c.schoolClassRoomName.includes(nom.slice(-2)))
  if (!classe) throw new Error(`classe « ${nom} » introuvable`)
  const [year, number] = sessionAInscrire.value.split('-').map(Number)
  const r = await apiFetch(`${API_BASE}/api/Inscriptions/inscrire`, {
    method: 'POST',
    body: JSON.stringify({
      year, number,
      items: [{ studentId: form.value.participantId || null, schoolClassRoomId: classe.schoolClassRoomId, candidatureId }],
    }),
  })
  if (!r?.ok) throw new Error(r ? await readApiError(r) : 'session expirée')
  return r.json()
}

async function save({ inscrire = false } = {}) {
  triedSave.value = true
  error.value = ''
  if (tooLongMessages.value.length) {
    error.value = `Impossible d'enregistrer — ${tooLongMessages.value.join(' ')}`
    return
  }
  if (missingFields.value.length) {
    error.value = `Impossible d'enregistrer — ${missingFields.value.length > 1 ? 'champs manquants' : 'champ manquant'} : ${missingFields.value.map(f => f.label).join(', ')}.`
    return
  }
  saving.value = true
  try {
    const id = form.value.candidatureId
    if (!id) {
      // Évite les doublons (ex. nouvelle tentative après un message d'erreur alors que la
      // première création avait abouti).
      const existing = await findExistingCandidature()
      if (existing && !window.confirm(
        `Une candidature « ${existing.nom} ${existing.prenom || ''} » existe déjà (demande du ${existing.dateDemande ? moment(existing.dateDemande).format('DD.MM.YYYY') : '—'}, statut : ${existing.statut || '—'}).\n\nCréer quand même une nouvelle candidature ?`
      )) return
    }

    const res = await apiFetch(`${API_BASE}/api/Candidatures${id ? `/${id}` : ''}`, {
      method: id ? 'PUT' : 'POST',
      body: JSON.stringify({
        ...form.value,
        motifStatut: motifRequis.value ? form.value.motifStatut : null,
        commentaireStatut: motifRequis.value ? form.value.commentaireStatut : null,
      }),
    })
    if (!res) {
      error.value = 'Session expirée : reconnectez-vous puis réessayez.'
      return
    }
    if (!res.ok) {
      error.value = `Non enregistré : ${await readApiError(res)}`
      return
    }
    // Statut passé à « Inscrit-e » : l'API ajoute la personne à la liste de présence de la
    // session visée et dit si c'est fait (ou pourquoi ce n'est pas possible).
    const reponse = await res.json().catch(() => ({}))
    if (reponse?.updatedAt) {
      form.value.updatedAt = reponse.updatedAt
      form.value.updatedByName = reponse.updatedByName
    }
    const inscriptionAuto = reponse?.inscription || null
    if (!id) {
      // La candidature existe désormais : une nouvelle tentative la modifiera au lieu d'en
      // créer une seconde.
      const { candidatureId } = reponse
      form.value.candidatureId = candidatureId
      try {
        for (const kind of KINDS) {
          const text = pending.value[kind].trim()
          if (text) await postComment(candidatureId, kind, text)
        }
      } catch (e) {
        emit('saved')
        error.value = "La candidature a été créée, mais une remarque n'a pas pu être enregistrée : ajoutez-la à nouveau ci-dessous."
        KINDS.forEach(loadThread)
        snapshot.value = serialize()
        return
      }
    }
    if (inscrire) {
      try {
        const { inscrits, fichesCreees } = await inscrireDansSession(form.value.candidatureId)
        emit('saved')
        close()
        store.dispatch('notification/add', {
          type: 'success',
          message: inscrits
            ? `Candidature enregistrée et inscription dans ${sessionAInscrireLabel.value} faite.${fichesCreees ? ' Fiche participant·e créée.' : ''}`
            : `Candidature enregistrée (déjà inscrit·e dans ${sessionAInscrireLabel.value}).`,
        })
      } catch (e) {
        emit('saved')
        snapshot.value = serialize()
        error.value = `Candidature enregistrée, mais l'inscription n'a pas pu être faite : ${e.message || e}`
      }
      return
    }
    emit('saved')
    if (inscriptionAuto && !inscriptionAuto.ok) {
      // Statut enregistré, mais pas sur la liste de présence : on garde la fiche ouverte.
      snapshot.value = serialize()
      error.value = `Candidature enregistrée. ${inscriptionAuto.message}`
      return
    }
    close()
    store.dispatch('notification/add', {
      type: 'success',
      message: inscriptionAuto ? `Candidature enregistrée. ${inscriptionAuto.message}` : 'Candidature enregistrée.',
    })
  } catch (e) {
    error.value = `Non enregistré : connexion au serveur impossible (${e.message || e}). Réessayez.`
  } finally {
    saving.value = false
  }
}

async function findExistingCandidature() {
  const key = normalizeSearch(`${form.value.nom || ''} ${form.value.prenom || ''}`)
  if (!key) return null
  const res = await apiFetch(`${API_BASE}/api/Candidatures`)
  if (!res?.ok) return null
  const list = await res.json()
  return list.find(c => normalizeSearch(`${c.nom || ''} ${c.prenom || ''}`) === key) || null
}

async function confirmDelete() {
  await apiFetch(`${API_BASE}/api/Candidatures/${form.value.candidatureId}`, { method: 'DELETE' })
  deleteDialog.value = false
  emit('saved')
  close()
}

// ─── Fils de remarques datées ───
async function loadThread(kind) {
  const res = await apiFetch(`${API_BASE}/api/Candidatures/${form.value.candidatureId}/comments?kind=${kind}`)
  if (res?.ok) threads.value[kind] = await res.json()
}

const postComment = (candidatureId, kind, text) => apiFetch(`${API_BASE}/api/Candidatures/${candidatureId}/comments`, {
  method: 'POST',
  body: JSON.stringify({ text, kind }),
})

async function addComment(kind, text) {
  await postComment(form.value.candidatureId, kind, text)
  await loadThread(kind)
  emit('saved')
}

async function deleteComment(commentId) {
  const res = await apiFetch(`${API_BASE}/api/Candidatures/comments/${commentId}`, { method: 'DELETE' })
  if (res?.status === 403) error.value = "Seul·e l'auteur·e d'une remarque peut la supprimer."
  KINDS.forEach(loadThread)
}

function onAsCreated(as) {
  form.value.assistantSocialId = as.assistantSocialId
  emit('assistants-changed')
}
</script>

<style scoped>
.mis-a-jour-ligne { line-height: 1; margin-top: 2px; }
.internal-box {
  border: 1px dashed #b0a38a;
  background: #fbf8f1;
  border-radius: 8px;
}
.reprise-box {
  border: 1px solid #d6e4f5;
  background: #f4f8fd;
  border-radius: 8px;
}
.motif-box {
  border: 1px solid #ffccbc;
  border-left: 4px solid #e64a19;
  background: #fff6f2;
  border-radius: 8px;
}
.historique-statuts td { vertical-align: top; padding-top: 6px !important; padding-bottom: 6px !important; }
.status-box {
  border: 1px solid #f5c6c6;
  border-left: 4px solid #d32f2f;
  background: #fdf3f3;
  border-radius: 8px;
}
.missing-alert { flex: 1 1 auto; }
</style>
