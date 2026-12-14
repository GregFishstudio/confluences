<template>
  <v-container fluid class="pa-4">
    <div class="d-flex align-center mb-6">
      <v-btn icon variant="text" @click="goBack" class="mr-2">
        <v-icon>mdi-arrow-left</v-icon>
      </v-btn>
      <div class="flex-grow-1">
        <div class="text-h5 font-weight-bold">
          {{ isNew ? 'Nouveau marrainage' : `${form.prenom} ${form.nom}` }}
        </div>
        <MisAJour v-if="!isNew" :le="maj.le" :par="maj.par" />
      </div>

      <v-dialog v-if="!isNew" v-model="confirmDeleteDialog" max-width="480">
        <template #activator="{ props }">
          <v-btn v-bind="props" color="error" variant="outlined" prepend-icon="mdi-delete-outline">
            Supprimer
          </v-btn>
        </template>
        <v-card rounded="lg">
          <v-card-title class="py-4">Supprimer ce marrainage ?</v-card-title>
          <v-divider />
          <v-card-text class="pt-4">
            Cette action supprime définitivement {{ form.prenom }} {{ form.nom }}
            (commentaires et pièces jointes compris). Impossible à annuler.
          </v-card-text>
          <v-divider />
          <v-card-actions class="d-flex justify-end">
            <v-btn variant="text" color="grey" @click="confirmDeleteDialog = false">Annuler</v-btn>
            <v-btn color="error" :loading="deleting" @click="deleteThisMarrainage">Supprimer</v-btn>
          </v-card-actions>
        </v-card>
      </v-dialog>
    </div>

    <!-- Un seul endroit pour enregistrer : informations + réponses au questionnaire -->
    <PageSaveBar v-if="!isNew" :state="pageState" :error="saveError" :last-saved-at="lastSavedAt" @save="saveAll" />

    <!-- ── Nouveau marrainage : questionnaire d'inscription ── -->
    <v-row v-if="isNew">
      <v-col cols="12">
        <v-card class="pa-4 elevation-1 rounded-lg mb-4" variant="outlined">
          <div class="d-flex align-center justify-space-between mb-4">
            <div class="text-subtitle-1 font-weight-bold">Questionnaire d'inscription</div>
            <MarrainageQuestionManager @changed="loadQuestions" />
          </div>
          <MarrainageQuestionnaireForm :questions="questions" v-model="answers" />
          <div class="d-flex justify-end mt-2">
            <v-btn color="primary" :loading="saving" @click="createFromQuestionnaire">Créer le marrainage</v-btn>
          </div>
        </v-card>
      </v-col>
    </v-row>

    <v-row v-else>
      <v-col cols="12" md="7">
        <v-card class="pa-4 elevation-1 rounded-lg mb-4" variant="outlined">
          <div class="text-subtitle-1 font-weight-bold mb-4">Informations</div>
          <v-row dense>
            <v-col cols="6"><v-text-field v-model="form.prenom" label="Prénom" variant="outlined" density="compact" /></v-col>
            <v-col cols="6"><v-text-field v-model="form.nom" label="Nom" variant="outlined" density="compact" /></v-col>
            <v-col cols="3"><v-text-field v-model="form.commune" label="Commune" variant="outlined" density="compact" /></v-col>
            <v-col cols="3">
              <v-select
                v-model="form.region" :items="regionNames" label="Région" variant="outlined" density="compact" clearable
                :placeholder="regionSuggeree || ''" persistent-placeholder
                :hint="!form.region && regionSuggeree ? `Déduite de la commune : ${regionSuggeree}` : ''" persistent-hint
              />
            </v-col>
            <v-col cols="6"><v-text-field v-model="form.numero" label="Téléphone" variant="outlined" density="compact" /></v-col>
            <v-col cols="6"><v-text-field v-model="form.email" label="Email" variant="outlined" density="compact" /></v-col>
            <v-col cols="3">
              <v-text-field
                v-model="form.dateNaissance" type="date" label="Date de naissance" variant="outlined" density="compact"
                :hint="ageAffiche != null ? `${ageAffiche} ans${ageCalcule == null ? ' (déclaré)' : ''}` : ''" persistent-hint
              />
            </v-col>
            <v-col cols="3">
              <v-select v-model="form.sexe" :items="SEXES" label="Sexe" variant="outlined" density="compact" clearable />
            </v-col>
            <v-col cols="6"><v-text-field v-model="form.etatCivil" label="État civil" variant="outlined" density="compact" /></v-col>
            <v-col cols="6"><v-text-field v-model="form.profession" label="Profession" variant="outlined" density="compact" /></v-col>
            <v-col cols="12">
              <v-textarea v-model="form.remarqueParrain" label="Remarques générales concernant le parrain/la marraine" variant="outlined" auto-grow rows="2" />
            </v-col>

            <v-col cols="6"><v-text-field v-model="form.periodeDemande" type="date" label="Date de demande" variant="outlined" density="compact" /></v-col>
            <v-col cols="6">
              <v-select
                v-model="form.statut"
                :items="[{ title: 'Aucun', value: null }, ...MARRAINAGE_STATUTS_FICHE]"
                label="Statut"
                variant="outlined" density="compact"
                :hint="hasActiveRelationNow ? 'Nouveau·elle, en attente de binôme ou sans suite : arrête les relations en cours.' : ''"
                persistent-hint
              />
            </v-col>
            <!-- À relancer : date de relance (la fiche remonte en tête de liste ce jour-là) -->
            <v-col v-if="form.statut === 'a_relancer'" cols="6">
              <v-text-field
                v-model="form.dateRelance" type="date" label="Date de relance" variant="outlined" density="compact"
                hint="Ce jour-là, la fiche passe en tête de la liste des marrainages." persistent-hint
              />
            </v-col>
            <v-col cols="12" class="d-flex align-center flex-wrap ga-1">
              <span class="text-caption text-medium-emphasis mr-1">Affiché dans la liste :</span>
              <v-chip
                v-for="st in statutsListe" :key="st.value" :color="st.color" size="small" variant="flat" label
              >{{ st.title }}</v-chip>
              <span v-if="!statutsListe.length" class="text-caption text-grey">aucun statut</span>
            </v-col>
          </v-row>

          <v-divider class="my-4" />

          <div class="d-flex align-center justify-space-between mb-2">
            <div class="text-subtitle-2 font-weight-bold">Participant·e·s associé·e·s</div>
            <v-btn v-if="!isNew" size="small" variant="outlined" color="primary" icon="mdi-plus" @click="addParticipantDialog = true" />
          </div>

          <div v-if="!relations.length" class="text-caption text-grey mb-3">Aucun·e participant·e lié·e pour l'instant.</div>
          <v-card v-for="(rel, idx) in relations" :key="rel.participantId" variant="outlined" class="pa-3 mb-3">
            <div class="d-flex align-center justify-space-between mb-2">
              <div class="text-subtitle-2 font-weight-bold">Relation de marrainage/parrainage {{ idx + 1 }}</div>
              <v-btn icon="mdi-close" size="x-small" variant="text" title="Supprimer cette relation (erreur de saisie)" @click="removeParticipant(rel.participantId)" />
            </div>
            <v-row dense>
              <v-col cols="12" md="3">
                <MoisAnneeField
                  :model-value="rel.dateDebut" label="Début (mois et année)"
                  @update:model-value="v => updateRelation(rel, { dateDebut: v })"
                />
                <MoisAnneeField
                  v-if="!rel.actif" class="mt-2"
                  :model-value="rel.dateFin" label="Fin (mois et année)"
                  @update:model-value="v => updateRelation(rel, { dateFin: v })"
                />
              </v-col>
              <v-col cols="12" md="4">
                <div class="text-caption text-grey">Participant·e</div>
                <a href="#" class="participant-link font-weight-bold" @click.prevent="goToParticipant(rel.participantId)">
                  {{ rel.firstname }} {{ rel.lastName }}
                </a>
              </v-col>
              <v-col cols="6" md="2">
                <div class="text-caption text-grey">Téléphone</div>
                <div>{{ rel.phoneNumber || '—' }}</div>
              </v-col>
              <v-col cols="6" md="3">
                <div class="text-caption text-grey">Email</div>
                <div>{{ rel.email || '—' }}</div>
              </v-col>
              <v-col cols="6" md="3">
                <v-switch
                  :model-value="rel.actif"
                  @update:model-value="v => changerActifRelation(rel, v)"
                  label="Actif" :color="rel.actif ? 'success' : 'error'" hide-details
                />
              </v-col>
              <!-- Annonce de la relation à l'AS du/de la filleul·e -->
              <v-col cols="6" md="3">
                <v-select
                  :model-value="rel.statutAnnonceAS" :items="ANNONCE_AS" label="Annonce à l'AS"
                  variant="outlined" density="compact" hide-details clearable
                  :hint="rel.dateAnnonceAS ? `Annoncé le ${formatDateCourte(rel.dateAnnonceAS)}` : ''" persistent-hint
                  @update:model-value="v => updateRelation(rel, { statutAnnonceAS: v || '' })"
                >
                  <template #selection="{ item }"><v-chip size="small" label :color="item.raw.color" variant="tonal">{{ item.title }}</v-chip></template>
                </v-select>
              </v-col>
              <v-col cols="6" md="3" class="d-flex align-center">
                <v-checkbox
                  :model-value="rel.conventionFilleulSignee" label="Convention du/de la filleul·e signée"
                  density="compact" hide-details
                  @update:model-value="v => updateRelation(rel, { conventionFilleulSignee: !!v })"
                />
              </v-col>
              <v-col cols="12" md="3" v-if="!rel.actif">
                <v-select
                  :model-value="rel.ruptureInitiative" :items="RUPTURE_INITIATIVE" label="La rupture vient…"
                  variant="outlined" density="compact" hide-details clearable
                  @update:model-value="v => updateRelation(rel, { ruptureInitiative: v || '' })"
                />
              </v-col>
              <v-col cols="12" md="9" v-if="!rel.actif" class="d-flex align-center ga-1">
                <v-select
                  :model-value="rel.raisonInactivite"
                  @update:model-value="v => updateRelation(rel, { raisonInactivite: v })"
                  :items="raisonOptions"
                  label="Raison de l'inactivité"
                  variant="outlined" density="compact" clearable hide-details
                  class="flex-grow-1"
                />
                <InactivityReasonManager :reasons="inactivityReasons" @changed="loadInactivityReasons" />
              </v-col>
              <v-col cols="12">
                <v-textarea
                  v-model="rel.commentaire" label="Commentaire sur la relation (visible aussi sur la fiche du/de la participant·e)"
                  variant="outlined" density="compact" rows="1" auto-grow hide-details
                  @blur="saveCommentaireRelation(rel)"
                />
              </v-col>
            </v-row>
          </v-card>

          <v-dialog v-model="addParticipantDialog" max-width="480">
            <v-card rounded="lg">
              <v-card-title class="py-4">Associer un·e participant·e</v-card-title>
              <v-divider />
              <v-card-text class="pt-6">
                <v-autocomplete
                  v-model="newParticipantId"
                  :items="participantOptions"
                  item-title="label"
                  item-value="value"
                  label="Participant·e"
                  variant="outlined" density="compact"
                />
              </v-card-text>
              <v-divider />
              <v-card-actions class="d-flex justify-end">
                <v-btn variant="text" color="grey" @click="addParticipantDialog = false">Annuler</v-btn>
                <v-btn color="primary" :disabled="!newParticipantId" @click="addParticipant">Associer</v-btn>
              </v-card-actions>
            </v-card>
          </v-dialog>

          <v-row dense>
            <v-col cols="12">
              <v-textarea v-model="form.suivi" label="Suivi" variant="outlined" auto-grow rows="2" />
            </v-col>
          </v-row>
        </v-card>

        <FileAttachments
          v-if="!isNew"
          title="Convention et charte"
          controller="MarrainageFiles"
          id-key="marrainageFileId"
          :extra-fields="{ marrainageId: form.marrainageId }"
          :category-options="['Convention', 'Charte']"
          :exclude-categories="['Extrait de casier judiciaire', 'Documents personnels']"
          v-model="files"
        />

        <v-card v-if="!isNew" class="pa-4 elevation-1 rounded-lg mt-4" variant="outlined">
          <div class="text-subtitle-1 font-weight-bold mb-2">Extrait de casier judiciaire</div>
          <FileAttachments
            title=""
            controller="MarrainageFiles"
            id-key="marrainageFileId"
            :extra-fields="{ marrainageId: form.marrainageId }"
            fixed-category="Extrait de casier judiciaire"
            filter-category="Extrait de casier judiciaire"
            v-model="files"
          />
        </v-card>

        <v-card v-if="!isNew" class="pa-4 elevation-1 rounded-lg mt-4" variant="outlined">
          <div class="text-subtitle-1 font-weight-bold mb-2">Documents personnels (CV, etc.)</div>
          <FileAttachments
            title=""
            controller="MarrainageFiles"
            id-key="marrainageFileId"
            :extra-fields="{ marrainageId: form.marrainageId }"
            fixed-category="Documents personnels"
            filter-category="Documents personnels"
            v-model="files"
          />
        </v-card>

        <v-card v-if="nonCoreQuestions.length" class="pa-4 elevation-1 rounded-lg mt-4" variant="outlined">
          <div class="d-flex align-center justify-space-between mb-4">
            <div>
              <div class="text-subtitle-1 font-weight-bold">Réponses au questionnaire</div>
              <div class="text-caption text-medium-emphasis">
                <template v-if="form.questionnaireSaisiLe">
                  Saisi le {{ formatDateTime(form.questionnaireSaisiLe) }}<span v-if="form.questionnaireSaisiPar"> par {{ form.questionnaireSaisiPar }}</span>
                </template>
                <template v-else>Date et auteur·e de saisie non connus (réponses antérieures au suivi).</template>
              </div>
            </div>
            <MarrainageQuestionManager @changed="loadQuestions" />
          </div>
          <div class="text-caption text-grey mb-3">
            Prénom, nom, téléphone, email, commune, date de naissance, état civil et profession se modifient
            depuis "Informations" ci-dessus — ils ne sont pas répétés ici.
          </div>
          <MarrainageQuestionnaireForm :questions="nonCoreQuestions" v-model="answers" />
        </v-card>
      </v-col>

      <v-col cols="12" md="5">
        <template v-if="!isNew">
          <CommentThread
            :comments="commentsGeneraux" title="Commentaires généraux"
            empty-text="Aucun commentaire général pour le moment."
            @submit="(t) => addComment(t, null)" @delete="deleteComment"
          />
          <CommentThread
            class="mt-4" :comments="commentsParrain" title="Concerne uniquement le parrain / la marraine"
            empty-text="Aucun commentaire sur le parrain / la marraine seul·e."
            input-label="Ajouter un commentaire (pas sur la relation ni le binôme)"
            @submit="(t) => addComment(t, 'parrain')" @delete="deleteComment"
          />
          <div class="text-caption text-medium-emphasis mt-2">
            Les commentaires sur une relation de marrainage se saisissent dans la relation (à gauche) :
            ils sont visibles aussi sur la fiche du/de la participant·e.
          </div>
        </template>
        <v-card v-else class="pa-4 elevation-1 rounded-lg" variant="outlined">
          <p class="text-body-2 text-medium-emphasis mb-0">
            Les commentaires et pièces jointes seront disponibles après la première sauvegarde.
          </p>
        </v-card>
      </v-col>
    </v-row>
  </v-container>
</template>

<script setup>
import { ref, computed, onMounted, watch, nextTick } from 'vue'
import { useStore } from 'vuex'
import { useRoute, useRouter } from 'vue-router'
import { retourOuListe } from '@/composables/useListMemory'
import axios from 'axios'
import FileAttachments from '@/components/FileAttachments.vue'
import CommentThread from '@/components/CommentThread.vue'
import MarrainageQuestionnaireForm from '@/components/MarrainageQuestionnaireForm.vue'
import PageSaveBar from '@/components/PageSaveBar.vue'
import MisAJour from '@/components/MisAJour.vue'
import { useUnsavedGuard, confirmDiscard } from '@/composables/useUnsavedGuard'
import MarrainageQuestionManager from '@/components/MarrainageQuestionManager.vue'
import InactivityReasonManager from '@/components/InactivityReasonManager.vue'
import MarrainageQuestionService from '@/services/marrainageQuestionService.js'
import MarrainageAnswerService from '@/services/marrainageAnswerService.js'
import { apiFetch } from '@/services/api'
import { MARRAINAGE_STATUTS_FICHE, statutsAffiches, statutInfo, ANNONCE_AS, RUPTURE_INITIATIVE } from '@/utils/marrainageStatut'
import MoisAnneeField from '@/components/MoisAnneeField.vue'
import { debutDuMois, ageDepuis } from '@/utils/dates'
import { useRegions, regionDeCommune } from '@/utils/regions'
import { parseDateFr } from '@/utils/dates'
import { normalizeSearch } from '@/utils/search'
import moment from 'moment/min/moment-with-locales'

const API_URL = import.meta.env.VITE_API_URL

const store = useStore()
const route = useRoute()
const router = useRouter()

// Revient à la page précédente (restaure la pagination de la liste) plutôt que de
// toujours pousser une nouvelle navigation vers la page 1 de la liste.
function goBack() {
  retourOuListe(router, 'Marrainages')
}

const isNew = computed(() => route.name === 'Marrainage-Nouveau')
const saving = ref(false)
const savingAnswers = ref(false)
const deleting = ref(false)
const confirmDeleteDialog = ref(false)
const files = ref([])
const comments = ref([])
// Une entrée par relation de marrainage/parrainage (une par participant·e lié·e),
// avec ses propres dates et statut d'activité — indépendants du statut de la marraine elle-même.
const relations = ref([])
const formatDateCourte = (d) => d ? new Date(d).toLocaleDateString('fr-CH') : ''
const hasActiveRelationNow = computed(() => relations.value.some(r => r.actif))

// Commentaires de la fiche : généraux (portee vide) ou ne concernant que le parrain / la marraine.
const commentsGeneraux = computed(() => comments.value.filter(c => c.portee !== 'parrain'))
const commentsParrain = computed(() => comments.value.filter(c => c.portee === 'parrain'))

// Statuts qui n'ont pas de sens avec une relation en cours (même règle que l'API).
const STATUTS_SANS_RELATION_ACTIVE = ['nouveau', 'en_attente', 'sans_suite']
// Ce que la liste affichera : « Actif·ve » si une relation est en cours, avec le statut de la
// fiche s'il reste pertinent (disponible, à vérifier, à relancer).
const statutsListe = computed(() => statutsAffiches({
  statut: form.value.statut,
  participantLinks: relations.value.filter(r => !r.legacy).map(r => ({ participantId: r.participantId, actif: r.actif })),
  participant: relations.value.some(r => r.legacy) ? { id: relations.value.find(r => r.legacy).participantId } : null,
}).map(statutInfo))

// Âge : calculé d'après la date de naissance ; à défaut, l'âge déclaré (anciennes fiches).
const ageCalcule = computed(() => ageDepuis(form.value.dateNaissance))
const ageAffiche = computed(() => ageCalcule.value ?? form.value.age ?? null)
const addParticipantDialog = ref(false)
const newParticipantId = ref(null)
const questions = ref([])
const answers = ref({})

// Raisons d'inactivité éditables par les formatrices (plus de liste figée dans le code).
const inactivityReasons = ref([])
const raisonOptions = computed(() => inactivityReasons.value.map(r => r.label))

async function loadInactivityReasons() {
  const res = await apiFetch(`${API_URL}/api/MarrainageInactivityReasons`)
  if (res && res.ok) inactivityReasons.value = await res.json()
}

const form = ref({
  marrainageId: null,
  prenom: '',
  nom: '',
  // `date` (ex-"date de démarrage" globale), `age`, `actif`/`raisonInactivite` (l'activité se
  // suit désormais par relation, via le statut "Actif·ve"), `charteSignee` et `relanceNotes` ne sont
  // plus affichés dans le formulaire (remplacés par les champs par relation / dateNaissance /
  // documents) mais restent chargés et renvoyés tels quels : le PUT remplace l'entité entière,
  // les omettre effacerait silencieusement ces valeurs historiques en base.
  date: null,
  numero: '',
  commune: '',
  email: '',
  age: null,
  dateNaissance: null,
  etatCivil: '',
  profession: '',
  sexe: null,
  actif: true,
  statut: null,
  region: null,
  // Lecture seule (renseignés par l'API à l'enregistrement des réponses).
  questionnaireSaisiPar: null,
  questionnaireSaisiLe: null,
  raisonInactivite: null,
  participantId: null,
  periodeDemande: '',
  remarqueParrain: '',
  filleulNom: '',
  telephoneFilleul: '',
  emailFilleul: '',
  suivi: '',
  extraitCasier: '',
  charteSignee: false,
  relanceNotes: '',
  dateRelance: null,
})

const participantOptions = computed(() =>
  (store.state.user?.users || []).map(u => ({
    label: `${u.prenom} ${u.nom}`,
    value: u.id
  }))
)

// « Mis à jour le … par … » (dernière action sur la fiche).
const maj = ref({ le: null, par: null })

function loadMarrainage(marrainage) {
  maj.value = { le: marrainage.updatedAt, par: marrainage.updatedByName }
  form.value = {
    marrainageId: marrainage.marrainageId,
    prenom: marrainage.prenom,
    nom: marrainage.nom,
    date: marrainage.date ? marrainage.date.substring(0, 10) : null,
    numero: marrainage.numero,
    commune: marrainage.commune,
    email: marrainage.email,
    age: marrainage.age,
    dateNaissance: marrainage.dateNaissance ? marrainage.dateNaissance.substring(0, 10) : null,
    etatCivil: marrainage.etatCivil,
    profession: marrainage.profession,
    sexe: marrainage.sexe,
    actif: marrainage.actif,
    statut: marrainage.statut,
    region: marrainage.region,
    questionnaireSaisiPar: marrainage.questionnaireSaisiPar,
    questionnaireSaisiLe: marrainage.questionnaireSaisiLe,
    raisonInactivite: marrainage.raisonInactivite,
    participantId: marrainage.participantId,
    periodeDemande: marrainage.periodeDemande ? marrainage.periodeDemande.substring(0, 10) : null,
    remarqueParrain: marrainage.remarqueParrain,
    filleulNom: marrainage.filleulNom,
    telephoneFilleul: marrainage.telephoneFilleul,
    emailFilleul: marrainage.emailFilleul,
    suivi: marrainage.suivi,
    extraitCasier: marrainage.extraitCasier,
    charteSignee: marrainage.charteSignee,
    relanceNotes: marrainage.relanceNotes,
    dateRelance: marrainage.dateRelance ? marrainage.dateRelance.substring(0, 10) : null,
  }
  files.value = marrainage.files || []
  comments.value = (marrainage.comments || []).slice().sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt))

  const links = (marrainage.participantLinks || []).filter(pl => pl.participant)
  // Le lien historique (Marrainage.ParticipantId/Participant) n'a pas de ligne
  // MarrainageParticipant associée avant la Phase 2 — on le représente ici sans dates.
  if (marrainage.participant && !links.some(pl => pl.participantId === marrainage.participant.id)) {
    links.unshift({ participant: marrainage.participant, participantId: marrainage.participant.id, actif: true, legacy: true })
  }
  relations.value = links.map(pl => ({
    participantId: pl.participantId,
    firstname: pl.participant?.firstname,
    lastName: pl.participant?.lastName,
    phoneNumber: pl.participant?.phoneNumber,
    email: pl.participant?.email,
    dateDebut: pl.dateDebut ? pl.dateDebut.substring(0, 10) : null,
    dateFin: pl.dateFin ? pl.dateFin.substring(0, 10) : null,
    actif: pl.actif ?? true,
    legacy: !!pl.legacy,
    raisonInactivite: pl.raisonInactivite ?? null,
    statutAnnonceAS: pl.statutAnnonceAS ?? null,
    dateAnnonceAS: pl.dateAnnonceAS ?? null,
    ruptureInitiative: pl.ruptureInitiative ?? null,
    conventionFilleulSignee: !!pl.conventionFilleulSignee,
    commentaire: pl.commentaire || '',
    commentaireEnregistre: pl.commentaire || '',
  }))
}

async function save() {
  saving.value = true
  // Date de relance : seulement pour « À relancer » ; vide = null (une chaîne vide serait refusée).
  if (form.value.statut !== 'a_relancer' || !form.value.dateRelance) form.value.dateRelance = null
  try {
    if (isNew.value) {
      const created = await store.dispatch('marrainage/createMarrainage', form.value)
      router.push({ name: 'Marrainage-Modifier', params: { id: created.marrainageId } })
    } else {
      const res = await store.dispatch('marrainage/editMarrainage', form.value)
      if (res?.data?.updatedAt) maj.value = { le: res.data.updatedAt, par: res.data.updatedByName }
    }
  } finally {
    saving.value = false
  }
}

// ─── Enregistrement (barre PageSaveBar) ───
// Informations et réponses au questionnaire s'enregistrent par le même bouton ; la page sait
// toujours s'il reste des modifications non enregistrées.
const formSnapshot = ref('')
const answersSnapshot = ref('')
const saveError = ref('')
const lastSavedAt = ref(null)
const takeSnapshot = () => {
  formSnapshot.value = JSON.stringify(form.value)
  answersSnapshot.value = JSON.stringify(answers.value)
}
const formDirty = computed(() => !!formSnapshot.value && JSON.stringify(form.value) !== formSnapshot.value)
const answersDirty = computed(() => !!answersSnapshot.value && JSON.stringify(answers.value) !== answersSnapshot.value)
const pageState = computed(() =>
  saving.value || savingAnswers.value ? 'saving'
    : saveError.value ? 'error'
    : formDirty.value || answersDirty.value ? 'dirty'
    : 'saved')

function messageErreur(e) {
  const status = e?.response?.status
  const data = e?.response?.data
  if (!e?.response) return 'pas de connexion au serveur'
  if (status === 400 || status === 409) return (typeof data === 'string' && data) || data?.title || 'données refusées'
  if (status >= 500) return 'erreur du serveur'
  return `erreur ${status}`
}

async function saveAll() {
  saveError.value = ''
  try {
    if (formDirty.value || !formSnapshot.value) await save()
    if (answersDirty.value) await saveAnswers()
    takeSnapshot()
    lastSavedAt.value = new Date()
    return true
  } catch (e) {
    saveError.value = messageErreur(e)
    return false
  }
}

useUnsavedGuard(() => !isNew.value && (formDirty.value || answersDirty.value), undefined, async () => {
  if (await saveAll()) return true
  return confirmDiscard(`Enregistrement impossible (${saveError.value}). Quitter quand même et perdre les modifications ?`)
})

async function deleteThisMarrainage() {
  deleting.value = true
  try {
    // route.params.id est toujours disponible dès le montage (contrairement à
    // form.value.marrainageId, qui ne se remplit qu'une fois loadMarrainage() terminé).
    await store.dispatch('marrainage/deleteMarrainage', route.params.id)
    confirmDeleteDialog.value = false
    router.push({ name: 'Marrainages' })
  } finally {
    deleting.value = false
  }
}

async function addParticipant() {
  if (!newParticipantId.value) return
  const dateDebut = debutDuMois()
  await axios.post(`${API_URL}/api/Marrainages/${form.value.marrainageId}/participants`, {
    participantId: newParticipantId.value,
    dateDebut
  })
  const participant = (store.state.user?.users || []).find(u => u.id === newParticipantId.value)
  if (participant && !relations.value.some(r => r.participantId === participant.id)) {
    relations.value.push({
      participantId: participant.id,
      firstname: participant.prenom,
      lastName: participant.nom,
      phoneNumber: participant.phoneNumber,
      email: participant.email,
      dateDebut,
      dateFin: null,
      actif: true,
      raisonInactivite: null,
      commentaire: '',
      commentaireEnregistre: '',
    })
  }
  apresActivationRelation()
  newParticipantId.value = null
  addParticipantDialog.value = false
}

// Supprimer efface la relation de l'historique du/de la participant·e : réservé aux erreurs de
// saisie. Une relation qui s'arrête se désactive (switch "Actif"), avec sa date de fin.
async function removeParticipant(participantId) {
  const ok = window.confirm(
    'Supprimer définitivement cette relation ?\n\n'
    + "Elle disparaîtra aussi de l'historique des marrainages du/de la participant·e. "
    + "Si le marrainage s'est arrêté, désactivez plutôt la relation (switch « Actif ») pour la garder dans l'historique."
  )
  if (!ok) return
  await axios.delete(`${API_URL}/api/Marrainages/${form.value.marrainageId}/participants/${participantId}`)
  relations.value = relations.value.filter(r => r.participantId !== participantId)
}

// Sauvegarde immédiate (pas besoin du bouton "Sauvegarder" général) : chaque relation a son
// propre cycle de vie, indépendant des autres champs du formulaire principal.
async function updateRelation(rel, changes) {
  Object.assign(rel, changes)
  await axios.patch(`${API_URL}/api/Marrainages/${form.value.marrainageId}/participants/${rel.participantId}`, {
    dateDebut: rel.dateDebut,
    dateFin: rel.dateFin,
    actif: rel.actif,
    raisonInactivite: rel.actif ? null : rel.raisonInactivite,
    commentaire: rel.commentaire ?? '',
    statutAnnonceAS: rel.statutAnnonceAS ?? '',
    ruptureInitiative: rel.actif ? '' : (rel.ruptureInitiative ?? ''),
    conventionFilleulSignee: !!rel.conventionFilleulSignee,
  })
  if ('statutAnnonceAS' in changes) rel.dateAnnonceAS = rel.statutAnnonceAS === 'annonce' ? (rel.dateAnnonceAS || new Date().toISOString()) : null
  rel.commentaireEnregistre = rel.commentaire ?? ''
  // Un lien historique devient une vraie relation dès sa première modification (créée par l'API).
  rel.legacy = false
}

// Switch « Actif » d'une relation : à l'arrêt, fin au mois en cours.
async function changerActifRelation(rel, actif) {
  await updateRelation(rel, { actif, dateFin: actif ? null : (rel.dateFin || debutDuMois()) })
  if (actif) apresActivationRelation()
}

// Une relation devient active : « nouveau·elle », « en attente de binôme » et « sans suite » ne
// s'appliquent plus (l'API retire déjà ce statut ; la fiche suit, sans modification en attente).
function apresActivationRelation() {
  if (!STATUTS_SANS_RELATION_ACTIVE.includes(form.value.statut)) return
  ignorerChangementStatut = true
  form.value.statut = null
  if (formSnapshot.value) {
    const snap = JSON.parse(formSnapshot.value)
    snap.statut = null
    formSnapshot.value = JSON.stringify(snap)
  }
}

// Choisir « nouveau·elle », « en attente de binôme » ou « sans suite » alors qu'une relation est
// en cours : on propose de l'arrêter (sinon le statut reste inchangé).
let ignorerChangementStatut = false
let chargementEnCours = false
watch(() => form.value.statut, async (nouveau, ancien) => {
  if (ignorerChangementStatut || chargementEnCours) { ignorerChangementStatut = false; return }
  const actives = relations.value.filter(r => r.actif && !r.legacy)
  if (!STATUTS_SANS_RELATION_ACTIVE.includes(nouveau) || !actives.length) return
  const titre = statutInfo(nouveau)?.title || nouveau
  const noms = actives.map(r => `${r.firstname || ''} ${r.lastName || ''}`.trim()).join(', ')
  const ok = window.confirm(
    `Passer en « ${titre} » arrête ${actives.length > 1 ? 'les relations en cours' : 'la relation en cours'} (${noms}).\n\n`
    + 'La date de fin sera le mois en cours ; vous pourrez ensuite choisir le motif de l\'arrêt.\n\nContinuer ?'
  )
  if (!ok) {
    ignorerChangementStatut = true
    form.value.statut = ancien
    return
  }
  for (const rel of actives) await updateRelation(rel, { actif: false, dateFin: rel.dateFin || debutDuMois() })
  // Le statut lui-même s'enregistre avec le reste de la fiche.
  await saveAll()
})

// Commentaire de la relation : enregistré en quittant le champ, s'il a changé (même commentaire
// que sur la fiche du/de la participant·e).
function saveCommentaireRelation(rel) {
  if ((rel.commentaire ?? '') === (rel.commentaireEnregistre ?? '')) return
  updateRelation(rel, {})
}

function goToParticipant(id) {
  router.push({ name: 'Participant-Detail', params: { id } })
}

function loadQuestions() {
  return MarrainageQuestionService.getQuestions(true).then(response => {
    questions.value = response.data
  })
}

// Insensible aux accents et à la casse, pour rester fiable même en cas de différences
// d'encodage entre le texte saisi ici et celui enregistré en base pour les questions.
function normalizeLabel(str) {
  return (str || '')
    .toString()
    .trim()
    .toLowerCase()
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
}

function findQuestionByLabel(needle) {
  const n = normalizeLabel(needle)
  return questions.value.find(q => normalizeLabel(q.label).includes(n))
}

function findQuestionByExactLabel(label) {
  const n = normalizeLabel(label)
  return questions.value.find(q => normalizeLabel(q.label) === n)
}

function answerFor(question) {
  if (!question) return ''
  return answers.value[question.marrainageQuestionId] || ''
}

// Questions déjà couvertes par les champs "Informations" (Prénom, Nom, Téléphone, Email,
// Commune, Âge, État civil, Profession) — inutile de les répéter dans le bloc questionnaire.
const CORE_LABELS = ['prenom', 'nom', 'numero de telephone', 'adresse e-mail', 'commune de residence', 'age', 'date de naissance', 'etat civil', 'profession']
const nonCoreQuestions = computed(() =>
  questions.value.filter(q => !CORE_LABELS.includes(normalizeLabel(q.label)))
)

async function createFromQuestionnaire() {
  saving.value = true
  try {
    const prenomQuestion = findQuestionByExactLabel('prénom')
    const nomQuestion = findQuestionByExactLabel('nom')
    const telQuestion = findQuestionByLabel('numéro de téléphone')
    const emailQuestion = findQuestionByLabel('adresse e-mail')
    const communeQuestion = findQuestionByLabel('commune de résidence')
    const ageQuestion = findQuestionByExactLabel('age')
    const dateNaissanceQuestion = findQuestionByLabel('date de naissance')
    const etatCivilQuestion = findQuestionByExactLabel('etat civil')
    const professionQuestion = findQuestionByExactLabel('profession')

    // On repart de form.value sans marrainageId (null pour un nouveau marrainage :
    // envoyer `null` casserait la désérialisation côté API, qui attend un int).
    const { marrainageId, ...formWithoutId } = form.value

    const ageValue = answerFor(ageQuestion)
    const dateNaissanceValue = answerFor(dateNaissanceQuestion)

    const payload = {
      ...formWithoutId,
      prenom: answerFor(prenomQuestion),
      nom: answerFor(nomQuestion),
      numero: answerFor(telQuestion),
      email: answerFor(emailQuestion),
      commune: answerFor(communeQuestion),
      // "45 ans" → 45 ; date tapée "03.03.1992" → 1992-03-03 (l'API refusait sinon toute la fiche).
      age: parseInt(ageValue, 10) || null,
      dateNaissance: parseDateFr(dateNaissanceValue) || null,
      etatCivil: answerFor(etatCivilQuestion),
      profession: answerFor(professionQuestion),
    }

    if (!payload.nom?.trim()) {
      store.dispatch('notification/add', { type: 'error', message: 'Le nom est obligatoire pour créer la fiche.' })
      return
    }

    // Évite les doublons : une fiche au même nom existe peut-être déjà (ex. création
    // précédente qui avait affiché une erreur alors qu'elle avait abouti).
    const existing = await findExistingMarrainage(payload.prenom, payload.nom)
    if (existing && !window.confirm(
      `Une fiche « ${existing.prenom} ${existing.nom} » existe déjà dans la liste.\n\n`
      + 'OK : créer quand même une nouvelle fiche\nAnnuler : ouvrir la fiche existante'
    )) {
      router.push({ name: 'Marrainage-Modifier', params: { id: existing.marrainageId } })
      return
    }

    const created = await store.dispatch('marrainage/createMarrainage', payload)

    const answerList = Object.entries(answers.value)
      .filter(([, value]) => value !== undefined && value !== null && value !== '')
      .map(([questionId, value]) => ({ questionId: Number(questionId), value: String(value) }))

    // La fiche existe désormais : même si l'enregistrement des réponses échoue, on l'ouvre
    // (rester sur "Nouveau marrainage" poussait à recréer la fiche, d'où des doublons).
    if (answerList.length) {
      try {
        await MarrainageAnswerService.saveAnswers(created.marrainageId, answerList)
      } catch (e) {
        store.dispatch('notification/add', {
          type: 'error',
          message: "La fiche a bien été créée, mais les réponses au questionnaire n'ont pas pu être enregistrées : complétez-les sur la fiche.",
        })
      }
    }

    router.push({ name: 'Marrainage-Modifier', params: { id: created.marrainageId } })
  } finally {
    saving.value = false
  }
}

async function findExistingMarrainage(prenom, nom) {
  const key = normalizeSearch(`${prenom || ''} ${nom || ''}`)
  if (!key) return null
  const list = await store.dispatch('marrainage/fetchMarrainages', {}) || []
  return list.find(m => normalizeSearch(`${m.prenom || ''} ${m.nom || ''}`) === key) || null
}

async function saveAnswers() {
  savingAnswers.value = true
  try {
    const answerList = Object.entries(answers.value)
      .filter(([, value]) => value !== undefined && value !== null && value !== '')
      .map(([questionId, value]) => ({ questionId: Number(questionId), value: String(value) }))
    await MarrainageAnswerService.saveAnswers(form.value.marrainageId, answerList)
    // Date et auteur·e enregistrés par l'API.
    const fresh = await store.dispatch('marrainage/fetchMarrainage', form.value.marrainageId)
    if (fresh) {
      form.value.questionnaireSaisiLe = fresh.questionnaireSaisiLe
      form.value.questionnaireSaisiPar = fresh.questionnaireSaisiPar
    }
  } finally {
    savingAnswers.value = false
  }
}

const { regionNames } = useRegions()
const SEXES = [
  { title: 'Femme', value: 'F' },
  { title: 'Homme', value: 'M' },
  { title: 'Autre', value: 'autre' },
]
const regionSuggeree = computed(() => regionDeCommune(form.value.commune))
const formatDateTime = (d) => d ? moment(d).format('DD.MM.YYYY') : ''

async function loadAnswers(marrainageId) {
  const response = await MarrainageAnswerService.getAnswers(marrainageId)
  const map = {}
  response.data.forEach(a => { map[a.marrainageQuestionId] = a.value })
  answers.value = map
}

async function addComment(text, portee = null) {
  const response = await axios.post(`${API_URL}/api/MarrainageComments`, {
    marrainageId: form.value.marrainageId,
    text,
    portee,
  })
  comments.value = [response.data, ...comments.value]
}

async function deleteComment(commentId) {
  await axios.delete(`${API_URL}/api/MarrainageComments/${commentId}`)
  comments.value = comments.value.filter(c => c.marrainageCommentId !== commentId)
}

async function initFromRoute() {
  chargementEnCours = true
  try {
    await loadQuestions()
    if (!isNew.value && route.params.marrainage) {
      loadMarrainage(route.params.marrainage)
      await loadAnswers(route.params.marrainage.marrainageId)
      takeSnapshot()
      saveError.value = ''
    }
  } finally {
    // Après le passage des observateurs déclenchés par le remplissage du formulaire.
    await nextTick()
    chargementEnCours = false
  }
}

onMounted(() => {
  store.dispatch('user/fetchUsers')
  loadInactivityReasons()
  initFromRoute()
})

// Naviguer de "Nouveau marrainage" vers la fiche fraîchement créée (ou d'une fiche à une
// autre) réutilise cette même instance de composant — sans ce watcher, "Informations"
// resterait vide tant que la page n'est pas rechargée manuellement.
watch(() => route.params.id, (newId, oldId) => {
  if (newId !== oldId) initFromRoute()
})
</script>

<style scoped>
.participant-link { color: #1976D2; text-decoration: underline; }
</style>
