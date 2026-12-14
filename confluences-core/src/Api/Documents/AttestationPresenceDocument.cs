using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using QuestPDF.Helpers;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Confluences.Domain.Entities;
using Api.Models.Dto.Attendance;

namespace Api.Documents
{
    public class SessionContext
    {
        public int      SessionMonth      { get; set; } = 1;
        public string   SessionType       { get; set; } = "fi";
        public int      SessionTargetDays { get; set; } = 20;
        public string   SessionName       { get; set; } = "";
        public DateTime SessionStartDate  { get; set; } = DateTime.MinValue;
        // Date de fin globale de la session (ex: 18 juin) — affichée sur la ligne « Mesure »
        public DateTime SessionEndDate    { get; set; } = DateTime.MinValue;
        // Périodes de 4 semaines depuis le début de la session, jusqu'à celle du relevé
        // (la dernière) : relevé principal + suivi cumulatif.
        public List<PeriodeReleve> Periodes { get; set; } = new();
    }

    public class PeriodeReleve
    {
        public string   Label      { get; set; } = "";   // "Semaines 5 à 8"
        public int      FirstWeek  { get; set; } = 1;    // numéro de la 1re semaine dans la session
        public DateTime Start      { get; set; }
        public DateTime End        { get; set; }
        public int      TargetDays { get; set; }         // jours programmés de la période (20, 10, 12…)
    }

    /// <summary>
    /// Relevé de présence d'une période (1/3, 2/3 ou 3/3) d'une session.
    ///
    /// Libellés et couleurs harmonisés (demande de novembre 2026) : les mêmes cinq situations,
    /// avec les mêmes termes et les mêmes couleurs, dans les indicateurs, le graphique circulaire
    /// et le calendrier journalier.
    ///
    /// Relevé final (3/3, joint au bilan — demande de décembre 2026) : indicateurs, taux, détail
    /// journalier et séries d'absences portent sur toute la session, avec le nombre total de
    /// jours de cours et sans graphique circulaire.
    /// </summary>
    public class AttestationPresenceDocument : IDocument
    {
        private readonly DateTime   _startDate;
        private readonly DateTime   _endDate;
        private readonly List<AttendanceEntryDto> _presences;
        private readonly ApplicationUser _stagiaire;
        private readonly byte[]     _logo;
        private readonly SessionContext _session;

        private static readonly CultureInfo Fr = new CultureInfo("fr-FR");

        private static readonly Color PrimaryColor = Color.FromHex("#1A2E44");
        private static readonly Color AccentColor  = Color.FromHex("#2CA6A4");
        private static readonly Color MediumGrey   = Color.FromHex("#6B7280");
        private static readonly Color NeutralBg    = Color.FromHex("#F3F4F6");

        // ── Catégories : un seul endroit pour les termes et les couleurs ─────────
        private sealed record Categorie(string Key, string Singulier, string Pluriel, string Strong, string Light, string Text);

        private static readonly Categorie CatPresence = new("p", "Présence",               "Présences",               "#2CA6A4", "#E3F4F3", "#1F7F7D");
        private static readonly Categorie CatAbsNJ    = new("a", "Absence non justifiée",  "Absences non justifiées", "#E07050", "#FBE4DD", "#B8472B");
        private static readonly Categorie CatAbsJ     = new("e", "Absence justifiée",      "Absences justifiées",     "#E8B04B", "#FDF2DC", "#A6731A");
        // Présence partielle : bleu soutenu, bien distinct du turquoise des présences (relevé journalier).
        private static readonly Categorie CatPartiel  = new("r", "Présence partielle",     "Présences partielles",    "#3F51B5", "#D9DDF5", "#283593");
        private static readonly Categorie CatConge    = new("c", "Congé autorisé",         "Congés autorisés",        "#8FA98F", "#ECF1EC", "#4E6E4E");
        private static readonly Categorie CatVisite   = new("v", "Visite à domicile",      "Visites à domicile",      "#CE93D8", "#F5E8F7", "#7B1FA2");

        // Total des jours de cours (relevé final) : pas un statut, seulement un indicateur.
        private static readonly Categorie CatTotal    = new("t", "Jour de cours au total", "Jours de cours au total", "#1A2E44", "#E5E9EE", "#1A2E44");

        // Séries d'absences : statuts comptés comme jour d'absence. À valider avec Confluences
        // (cf. demande : « définir la prise en compte des absences justifiées et des présences
        // partielles ») — par défaut, absences justifiées et non justifiées comptent ; une
        // présence partielle interrompt la série ; fériés, vacances et jours sans cours sont
        // ignorés (ils ne comptent pas et n'interrompent pas la série).
        private static readonly HashSet<string> StatutsSerie = new() { "a", "e" };
        private const int SerieMin = 3;

        private readonly TextStyle _baseStyle;

        public AttestationPresenceDocument(
            DateTime startDate,
            DateTime endDate,
            List<AttendanceEntryDto> presences,
            List<ApplicationUser> stagiaires,
            byte[] logo    = null,
            byte[] _unused = null,
            SessionContext session = null)
        {
            _endDate = endDate.Date;
            _session = session ?? new SessionContext();
            _startDate = _session.SessionStartDate > DateTime.MinValue
                ? _session.SessionStartDate.Date
                : startDate.Date;

            _presences = presences ?? new List<AttendanceEntryDto>();
            _stagiaire = stagiaires?.FirstOrDefault()
                ?? throw new ArgumentException("La liste de stagiaires est vide ou nulle.");
            _logo = logo ?? Array.Empty<byte>();

            _baseStyle = TextStyle.Default
                .FontFamily("Arial").FontSize(10).FontColor(PrimaryColor);
        }

        private bool IsTelecours => _session.SessionType?.ToLower().Contains("tele") == true;

        private List<PeriodeReleve> Periodes => _session.Periodes?.Count > 0
            ? _session.Periodes
            : new List<PeriodeReleve> { new PeriodeReleve { Label = "Période", Start = _startDate, End = _endDate, TargetDays = _session.SessionTargetDays } };

        // Dernière période de la session : le relevé couvre alors toute la session.
        private bool EstFinal => Periodes.Count >= 3;

        public DocumentMetadata GetMetadata() => new DocumentMetadata
        {
            Title  = $"Relevé de présence - {_stagiaire.LastName?.Trim()} {_stagiaire.Firstname?.Trim()}",
            Author = "Association Confluences"
        };

        public void Compose(IDocumentContainer document)
        {
            document.Page(page =>
            {
                page.Margin(32);
                page.DefaultTextStyle(_baseStyle);
                page.Size(PageSizes.A4);

                page.Header().Element(RenderHeader);
                page.Content().Element(RenderContent);
                page.Footer().Element(RenderFooter);
            });
        }

        // ── En-tête : logo à gauche / titre + numéro de période à droite ─────────
        // (l'adresse postale de l'association n'apparaît plus)
        private void RenderHeader(IContainer container)
        {
            int numPeriode = Math.Max(1, Math.Min(3, Periodes.Count));
            container.PaddingBottom(10)
                .Border(1).BorderColor(Colors.Grey.Lighten2)
                .PaddingVertical(8).PaddingHorizontal(12).Row(row =>
                {
                    row.RelativeItem().AlignMiddle().Element(c =>
                    {
                        if (_logo.Length > 0)
                            c.Height(38).AlignLeft().Image(_logo).FitHeight();
                        else
                            c.Text("Confluences").FontSize(15).Bold().FontColor(AccentColor);
                    });

                    row.RelativeItem().AlignRight().AlignMiddle().Column(col =>
                    {
                        col.Item().AlignRight()
                            .Text("RELEVÉ DE PRÉSENCE").FontSize(18).Bold().FontColor(PrimaryColor);
                        col.Item().AlignRight()
                            .Text(EstFinal ? "Relevé final · session complète" : $"Période {numPeriode} / 3").FontSize(11).SemiBold().FontColor(AccentColor);
                    });
                });
        }

        // ── Pied de page ──────────────────────────────────────────────────────
        private void RenderFooter(IContainer container)
        {
            container.Column(col =>
            {
                col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten2);
                col.Item().PaddingTop(4)
                    .Text($"Lausanne, le {_endDate.ToString("d MMMM yyyy", Fr)}")
                    .FontSize(9).FontColor(PrimaryColor);
            });
        }

        // ── Statistiques d'une période ────────────────────────────────────────
        // Mêmes règles que la fiche de présence : absences = A + E + ½ R ; fériés, vacances et
        // congés autorisés (C) réduisent les jours retenus — un congé n'est jamais une absence ;
        // "n" = jour hors inscription (ni absence, ni déduit).
        private sealed class Stats
        {
            public int A, E, R, S, V, F, Vac, C, Total;
            public int Target;
            public double AbsScore => A + E + R * 0.5;
            // Jours de cours = présences + absences + présences partielles + congés (+ visites) :
            // jours programmés moins fériés et vacances.
            public int JoursCours => Target > 0 ? Math.Max(1, Target - F - Vac) : Math.Max(0, Total - F - Vac);
            public int Retenus => Target > 0
                ? Math.Max(1, Target - F - Vac - C)
                : Math.Max(0, Total - F - Vac - C - V);
            // Taux = 100 − taux d'absence arrondi demi-bas (12.5 → 12), comme la fiche de présence.
            public double Rate => Retenus > 0
                ? Math.Max(0.0, 100.0 - Math.Ceiling(AbsScore / Retenus * 100.0 - 0.5))
                : 100.0;
        }

        private List<(DateTime Date, string Statut)> Jours(DateTime start, DateTime end)
        {
            var id = _stagiaire.Id.ToString();
            return _presences
                .Where(p => p.StagiaireId != null &&
                            p.StagiaireId.Equals(id, StringComparison.OrdinalIgnoreCase) &&
                            p.Date.Date >= start && p.Date.Date <= end)
                .Select(p => (p.Date.Date, N(p.Statut)))
                .OrderBy(p => p.Item1)
                .ToList();
        }

        private Stats ComputeStats(DateTime start, DateTime end, int target)
        {
            var days = Jours(start, end).Select(j => j.Statut).Where(s => s != "n").ToList();
            return new Stats
            {
                A = days.Count(s => s == "a"), E = days.Count(s => s == "e"), R = days.Count(s => s == "r"),
                S = days.Count(s => s == "s"), V = days.Count(s => s == "v"), F = days.Count(s => s == "f"),
                Vac = days.Count(s => s == "vac"), C = days.Count(s => s == "c"), Total = days.Count,
                Target = target,
            };
        }

        private static Stats Cumuler(List<Stats> l) => new Stats
        {
            A = l.Sum(x => x.A), E = l.Sum(x => x.E), R = l.Sum(x => x.R), S = l.Sum(x => x.S), V = l.Sum(x => x.V),
            F = l.Sum(x => x.F), Vac = l.Sum(x => x.Vac), C = l.Sum(x => x.C), Total = l.Sum(x => x.Total),
            Target = l.All(x => x.Target > 0) ? l.Sum(x => x.Target) : 0,
        };

        // ── Contenu principal ─────────────────────────────────────────────────
        private void RenderContent(IContainer container)
        {
            var periodes = Periodes;
            // Relevé final : toute la session ; sinon la période du relevé.
            var courante = !EstFinal ? periodes[^1] : new PeriodeReleve
            {
                Label     = CumulLabel(periodes) is var l && l.StartsWith("semaines") ? "S" + l.Substring(1) : "Session",
                FirstWeek = periodes[0].FirstWeek,
                Start     = periodes[0].Start,
                End       = periodes[^1].End,
            };
            // Cumul des périodes (et non un calcul à part) : même taux que la ligne « Cumul » du tableau.
            var st = EstFinal
                ? Cumuler(periodes.Select(p => ComputeStats(p.Start, p.End, p.TargetDays)).ToList())
                : ComputeStats(courante.Start, courante.End, courante.TargetDays);

            int retenus = st.Retenus;
            double presentsExact = Math.Max(0.0, retenus - st.AbsScore);

            // Visites à domicile (télécours) : catégorie à part. Les présences partielles comptent
            // pour ½ jour d'absence : la part « présence » de la journée reste dans les présences.
            double visitesSlice  = IsTelecours ? st.V : 0.0;
            double presentsSlice = Math.Max(0.0, presentsExact - visitesSlice - st.R * 0.5);
            int    presentsAffiche = (int)Math.Round(presentsSlice);

            // Pas de graphique sur le relevé final.
            var slices = EstFinal ? null : new List<(double count, SKColor color)>
            {
                (presentsSlice, SKColor.Parse(CatPresence.Strong)),
                (visitesSlice,  SKColor.Parse(CatVisite.Strong)),
                (st.A,          SKColor.Parse(CatAbsNJ.Strong)),
                (st.E,          SKColor.Parse(CatAbsJ.Strong)),
                (st.R,          SKColor.Parse(CatPartiel.Strong)),   // une présence partielle = un jour
                (st.C,          SKColor.Parse(CatConge.Strong)),
            }.Where(s => s.count > 0).ToList();

            byte[] chartPng = slices == null ? null : GenerateDonutPng(slices);

            container.Column(col =>
            {
                col.Spacing(7);

                RenderInfos(col.Item(), courante);

                // ── Indicateurs ────────────────────────────────────────────────
                col.Item().Row(row =>
                {
                    row.Spacing(4);
                    if (EstFinal)
                        row.RelativeItem().Element(c => StatBox(c, st.JoursCours, CatTotal));
                    row.RelativeItem().Element(c => StatBox(c, presentsAffiche, CatPresence));
                    row.RelativeItem().Element(c => StatBox(c, st.A, CatAbsNJ));
                    row.RelativeItem().Element(c => StatBox(c, st.E, CatAbsJ));
                    row.RelativeItem().Element(c => StatBox(c, st.R, CatPartiel));
                    row.RelativeItem().Element(c => StatBox(c, st.C, CatConge));
                    if (IsTelecours && st.V > 0)
                        row.RelativeItem().Element(c => StatBox(c, st.V, CatVisite));
                });

                // ── Graphique + taux (relevé final : taux global seul) ────────
                if (EstFinal) col.Item().Element(c => RenderTauxGlobal(c, st));
                else col.Item().Text("Répartition des présences").FontSize(11).Bold().FontColor(AccentColor);
                if (!EstFinal) col.Item().Row(row =>
                {
                    row.ConstantItem(150).Height(110).AlignCenter().Image(chartPng).FitArea();

                    row.RelativeItem().AlignMiddle().PaddingLeft(16).Column(c =>
                    {
                        c.Item().Text($"{st.Rate:F0} %").FontSize(28).Bold().FontColor(PrimaryColor);
                        c.Item().Text("de présence sur la période").FontSize(10).FontColor(MediumGrey);
                        int prog = st.Target > 0 ? st.Target : st.Total;
                        c.Item().PaddingTop(4)
                            .Text($"{retenus} jour{(retenus > 1 ? "s" : "")} pris en compte / {prog} programmé{(prog > 1 ? "s" : "")}")
                            .FontSize(9).FontColor(MediumGrey);
                        c.Item().Text($"{FormatJours(st.AbsScore)} d'absence équivalente")
                            .FontSize(9).FontColor(MediumGrey);
                        if (st.C > 0)
                            c.Item().Text($"{FormatJours(st.C)} de congé autorisé, non compté{(st.C > 1 ? "s" : "")} comme absence")
                                .FontSize(9).FontColor(Color.FromHex(CatConge.Text));
                    });
                });

                // ── Calendrier journalier ─────────────────────────────────────
                col.Item().Text(EstFinal ? "Détail journalier des présences et des absences sur toute la session" : "Détail journalier des présences").FontSize(11).Bold().FontColor(AccentColor);
                col.Item().Element(c => RenderCalendrier(c, courante));

                // ── Séries d'absences ─────────────────────────────────────────
                var series = SeriesAbsences(courante.Start, courante.End);
                if (series.Count > 0)
                {
                    col.Item().Background(Color.FromHex(CatAbsNJ.Light)).Padding(6).Column(c =>
                    {
                        c.Item().Text($"Absences de {SerieMin} jours consécutifs ou plus")
                            .FontSize(9.5f).Bold().FontColor(Color.FromHex(CatAbsNJ.Text));
                        foreach (var (debut, fin, nb) in series)
                            c.Item().Text($"Du {debut.ToString("dddd d MMMM", Fr)} au {fin.ToString("dddd d MMMM yyyy", Fr)} : {nb} jours")
                                .FontSize(9).FontColor(PrimaryColor);
                    });
                }

                // ── Suivi cumulatif ───────────────────────────────────────────
                col.Item().Text("Suivi cumulatif depuis le début de la session").FontSize(11).Bold().FontColor(AccentColor);
                RenderCumul(col.Item(), periodes);

                col.Item().Text("Absence équivalente : une absence (justifiée ou non) compte 1 jour, une présence partielle ½ jour. " +
                                "Les congés autorisés par les assistant·e·s sociaux·ales et les jours fériés ne sont pas des absences : " +
                                "ils sont retirés des jours pris en compte.")
                    .FontSize(7.5f).FontColor(MediumGrey);
            });
        }

        // ── Taux de présence global (relevé final) ────────────────────────────
        private static void RenderTauxGlobal(IContainer container, Stats st)
        {
            static string Nb(int n, string mot) => $"{n} {mot}{(n > 1 ? "s" : "")}";
            int prog = st.Target > 0 ? st.Target : st.Total;
            var deductions = new List<string>();
            if (st.F > 0)   deductions.Add(st.F > 1 ? $"{st.F} jours fériés" : "1 jour férié");
            if (st.Vac > 0) deductions.Add($"{Nb(st.Vac, "jour")} de vacances");
            string total = $"{Nb(st.JoursCours, "jour")} de cours au total"
                + (deductions.Count > 0 ? $" ({prog} programmés, moins {string.Join(" et ", deductions)})" : "");

            container.Border(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5).PaddingHorizontal(10).Row(row =>
            {
                row.AutoItem().AlignMiddle().Text($"{st.Rate:F0} %").FontSize(26).Bold().FontColor(PrimaryColor);
                row.RelativeItem().AlignMiddle().PaddingLeft(14).Column(c =>
                {
                    c.Item().Text("Taux de présence global sur l'ensemble de la session").FontSize(10.5f).Bold().FontColor(PrimaryColor);
                    c.Item().Text(total).FontSize(9).FontColor(MediumGrey);
                    c.Item().Text($"{FormatJours(st.AbsScore)} d'absence équivalente"
                                  + (st.C > 0 ? $" · {FormatJours(st.C)} de congé autorisé, non compté{(st.C > 1 ? "s" : "")} comme absence" : ""))
                        .FontSize(9).FontColor(MediumGrey);
                });
            });
        }

        // ── Tableau d'identification ──────────────────────────────────────────
        // Participant·e / Mesure (avec dates de début et de fin) / Période.
        private void RenderInfos(IContainer container, PeriodeReleve courante)
        {
            string mesure = MesureLabel();
            DateTime debutMesure = _session.SessionStartDate > DateTime.MinValue ? _session.SessionStartDate : _startDate;
            if (_session.SessionEndDate > DateTime.MinValue)
                mesure += $" · du {debutMesure.ToString("d MMMM yyyy", Fr)} au {_session.SessionEndDate.ToString("d MMMM yyyy", Fr)}";

            string periode = $"{courante.Start.ToString("d MMMM", Fr)} au {courante.End.ToString("d MMMM yyyy", Fr)}";
            if (courante.Label.StartsWith("Semaines"))
                periode += $" · {courante.Label.ToLower(Fr)}";

            var rows = new List<(string, string)>
            {
                ("Participant·e", $"{_stagiaire.Firstname?.Trim()} {_stagiaire.LastName?.Trim()}".Trim()),
                ("Mesure",        mesure),
                ("Période",       periode),
            };
            if (_stagiaire.DateFinParticipation.HasValue)
            {
                string motif = string.IsNullOrWhiteSpace(_stagiaire.RaisonInterruptionMesure)
                    ? "" : $" Motif : {_stagiaire.RaisonInterruptionMesure.Trim()}.";
                rows.Add(("Interruption", $"Mesure interrompue le {_stagiaire.DateFinParticipation.Value.ToString("d MMMM yyyy", Fr)}.{motif}"));
            }

            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(105);
                    c.RelativeColumn();
                });

                foreach (var (label, value) in rows)
                {
                    // AlignMiddle sur les deux cellules : le libellé et la valeur restent alignés
                    // même quand la valeur passe sur deux lignes.
                    table.Cell().Background(AccentColor)
                        .BorderBottom(0.5f).BorderColor(Colors.White)
                        .PaddingVertical(5).PaddingLeft(10).AlignMiddle()
                        .Text(label).SemiBold().FontSize(9.5f).FontColor(Colors.White);

                    table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                        .PaddingVertical(5).PaddingLeft(10).AlignMiddle()
                        .Text(value).FontSize(9.5f).FontColor(PrimaryColor);
                }
            });
        }

        private string MesureLabel()
        {
            if (IsTelecours) return "Français en Télécours";
            var t = (_session.SessionType ?? "").ToLower();
            if (t.Contains("a2")) return "Français & Intégration · A2";
            if (t.Contains("a1")) return "Français & Intégration · A1";
            return "Français & Intégration";
        }

        // ── Calendrier compact lundi → vendredi ───────────────────────────────
        private void RenderCalendrier(IContainer container, PeriodeReleve courante)
        {
            var parJour = Jours(courante.Start, courante.End).ToDictionary(j => j.Date, j => j.Statut);
            var lundi = courante.Start.AddDays(-(((int)courante.Start.DayOfWeek + 6) % 7));
            int nbSemaines = (int)Math.Ceiling((courante.End - lundi).TotalDays / 7.0 + 0.0001);
            nbSemaines = Math.Max(1, nbSemaines);
            string[] jours = { "Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi" };

            container.Column(col =>
            {
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(28);
                        for (int i = 0; i < 5; i++) c.RelativeColumn();
                    });

                    table.Cell().Text("");
                    foreach (var j in jours)
                        table.Cell().PaddingBottom(2).AlignCenter().Text(j).FontSize(8).SemiBold().FontColor(MediumGrey);

                    for (int w = 0; w < nbSemaines; w++)
                    {
                        table.Cell().AlignMiddle().Text($"S{courante.FirstWeek + w}").FontSize(8.5f).Bold().FontColor(MediumGrey);
                        for (int d = 0; d < 5; d++)
                        {
                            var date = lundi.AddDays(w * 7 + d);
                            bool dansPeriode = date >= courante.Start && date <= courante.End;
                            string statut = dansPeriode && parJour.TryGetValue(date, out var s) ? s : null;
                            var cat = CategorieDe(statut);
                            string bg = cat?.Light ?? "#F3F4F6";
                            string bord = cat?.Strong ?? "#F3F4F6";
                            string mention = statut switch
                            {
                                "f"   => "Jour férié",
                                "vac" => "Vacances",
                                "n"   => "Hors inscription",
                                // En plus de la couleur : présence partielle écrite en toutes lettres.
                                "r"   => "Partielle",
                                _     => "",
                            };

                            // Relevé final : lignes plus basses, les 12 semaines tiennent sur une page.
                            table.Cell().Padding(1.5f).Background(Color.FromHex(bg))
                                .BorderLeft(3).BorderColor(Color.FromHex(bord))
                                .Height(EstFinal ? 14 : 22).PaddingHorizontal(4).AlignMiddle().Row(r =>
                                {
                                    r.AutoItem().Text(date.ToString("dd.MM", Fr)).FontSize(8.5f).SemiBold()
                                        .FontColor(dansPeriode && cat != null ? PrimaryColor : Color.FromHex("#9CA3AF"));
                                    if (mention != "")
                                        r.RelativeItem().AlignRight().Text(mention).FontSize(7)
                                            .FontColor(statut == "r" ? Color.FromHex(CatPartiel.Text) : MediumGrey);
                                });
                        }
                    }
                });

                // Légende : mêmes termes et mêmes couleurs que les indicateurs et le graphique
                col.Item().PaddingTop(4).Row(r =>
                {
                    var legende = new List<Categorie> { CatPresence, CatAbsNJ, CatAbsJ, CatPartiel, CatConge };
                    if (IsTelecours) legende.Add(CatVisite);
                    foreach (var cat in legende)
                    {
                        r.AutoItem().PaddingRight(10).Row(l =>
                        {
                            l.ConstantItem(9).Height(9).Background(Color.FromHex(cat.Strong));
                            l.AutoItem().PaddingLeft(3).Text(cat.Singulier).FontSize(7.5f).FontColor(MediumGrey);
                        });
                    }
                    r.AutoItem().Row(l =>
                    {
                        l.ConstantItem(9).Height(9).Background(NeutralBg).Border(0.5f).BorderColor(Colors.Grey.Lighten2);
                        l.AutoItem().PaddingLeft(3).Text("Pas de cours").FontSize(7.5f).FontColor(MediumGrey);
                    });
                });
            });
        }

        // Statut → catégorie affichée. Les journées de stage sont des présences ; les jours sans
        // cours (fériés, vacances, hors inscription, jours non programmés) restent neutres.
        private Categorie CategorieDe(string statut) => statut switch
        {
            null              => null,
            "p" or "s"        => CatPresence,
            "a"               => CatAbsNJ,
            "e"               => CatAbsJ,
            "r"               => CatPartiel,
            "c"               => CatConge,
            "v"               => IsTelecours ? CatVisite : CatPresence,
            _                 => null,   // f, vac, n
        };

        // Séries d'au moins SerieMin jours de cours d'absence consécutifs.
        private List<(DateTime Debut, DateTime Fin, int Nb)> SeriesAbsences(DateTime start, DateTime end)
        {
            var result = new List<(DateTime, DateTime, int)>();
            DateTime? debut = null, fin = null;
            int nb = 0;

            void Clore()
            {
                if (nb >= SerieMin) result.Add((debut!.Value, fin!.Value, nb));
                debut = null; fin = null; nb = 0;
            }

            foreach (var (date, statut) in Jours(start, end))
            {
                if (statut is "f" or "vac") continue;           // neutre : ni compté, ni interruption
                if (StatutsSerie.Contains(statut))
                {
                    debut ??= date; fin = date; nb++;
                }
                else Clore();
            }
            Clore();
            return result;
        }

        // ── Tableau cumulatif ─────────────────────────────────────────────────
        private void RenderCumul(IContainer container, List<PeriodeReleve> periodes)
        {
            var lignes = periodes.Select(p => (p.Label, Stats: ComputeStats(p.Start, p.End, p.TargetDays))).ToList();
            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(2.2f);
                    c.RelativeColumn(1.4f);
                    c.RelativeColumn(1.3f);
                    c.RelativeColumn(1.4f);
                    c.RelativeColumn(1f);
                });

                void Head(string t) => table.Cell().Background(NeutralBg)
                    .PaddingVertical(3).PaddingHorizontal(6).Text(t).FontSize(8.5f).SemiBold().FontColor(MediumGrey);
                Head("Période");
                Head("Jours prévus");
                Head("Congés autorisés");
                Head("Absence équivalente");
                Head("Présence");

                void Line(string label, Stats s, bool cumul)
                {
                    var bg = cumul ? Color.FromHex("#EEF6F6") : Colors.White;
                    int prog = s.Target > 0 ? s.Target : s.Total;
                    string progTxt = s.Retenus != prog ? $"{prog} ({s.Retenus} retenus)" : $"{prog}";
                    void Cell(string t, bool bold = false)
                    {
                        var text = table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                            .PaddingVertical(3).PaddingHorizontal(6).Text(t).FontSize(9)
                            .FontColor(cumul ? AccentColor : PrimaryColor);
                        if (bold || cumul) text.Bold();
                    }
                    Cell(label);
                    Cell(progTxt);
                    Cell(s.C > 0 ? FormatJours(s.C) : "0");
                    Cell(FormatJours(s.AbsScore));
                    Cell($"{s.Rate:F0} %", true);
                }

                foreach (var (label, s) in lignes) Line(label, s, false);

                if (lignes.Count > 1)
                {
                    var cumul = Cumuler(lignes.Select(l => l.Stats).ToList());
                    Line($"Cumul {CumulLabel(periodes)}", cumul, true);
                }
            });
        }

        // "Semaines 1 à 4" + "Semaines 9 à 12" → "semaines 1 à 12"
        private static string CumulLabel(List<PeriodeReleve> periodes)
        {
            var first = periodes[0].Label;
            var last  = periodes[^1].Label;
            const string prefix = "Semaines ";
            if (first.StartsWith(prefix) && last.StartsWith(prefix))
            {
                var from = first.Substring(prefix.Length).Split(' ')[0];
                var to   = last.Substring(prefix.Length).Split(' ').Last();
                return $"semaines {from} à {to}";
            }
            return "depuis le début";
        }

        // ── Indicateur coloré ─────────────────────────────────────────────────
        private static void StatBox(IContainer container, int value, Categorie cat)
        {
            container.Background(Color.FromHex(cat.Light)).PaddingVertical(6).PaddingHorizontal(4).AlignCenter().Column(c =>
            {
                c.Item().AlignCenter().Text($"{value}").FontSize(18).Bold().FontColor(Color.FromHex(cat.Text));
                c.Item().AlignCenter().Text(value > 1 ? cat.Pluriel : cat.Singulier)
                    .FontSize(8).FontColor(Color.FromHex("#4A4A4A"));
            });
        }

        // ── Anneau (donut) sans étiquettes : la légende = les indicateurs ─────
        private static byte[] GenerateDonutPng(List<(double count, SKColor color)> slices)
        {
            const int S = 440;
            const float c = S / 2f, r = 200f, trou = 108f;

            using var surface = SKSurface.Create(new SKImageInfo(S, S, SKColorType.Rgba8888, SKAlphaType.Premul));
            var canvas = surface.Canvas;
            canvas.Clear(SKColors.White);

            double total = slices.Sum(s => s.count);
            if (total <= 0)
            {
                using var p = new SKPaint { Color = new SKColor(225, 225, 225), IsAntialias = true };
                canvas.DrawCircle(c, c, r, p);
            }
            else if (slices.Count == 1)
            {
                // Une seule catégorie (ex. 100 % de présence) : disque plein, sans trait de séparation.
                using var p = new SKPaint { Color = slices[0].color, IsAntialias = true };
                canvas.DrawCircle(c, c, r, p);
            }
            else
            {
                var rect = new SKRect(c - r, c - r, c + r, c + r);
                float angle = -90f;
                foreach (var (count, color) in slices)
                {
                    float sweep = (float)(count / total * 360.0);
                    using var fill = new SKPaint { Color = color, IsAntialias = true, Style = SKPaintStyle.Fill };
                    using var path = new SKPath();
                    path.MoveTo(c, c);
                    path.ArcTo(rect, angle, sweep, false);
                    path.Close();
                    canvas.DrawPath(path, fill);

                    using var sep = new SKPaint { Color = SKColors.White, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3f };
                    canvas.DrawPath(path, sep);
                    angle += sweep;
                }
            }

            using (var hole = new SKPaint { Color = SKColors.White, IsAntialias = true })
                canvas.DrawCircle(c, c, trou, hole);

            using var img  = surface.Snapshot();
            using var data = img.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }

        private static string FormatJours(double count)
        {
            if (count == Math.Floor(count))
            {
                int n = (int)count;
                return $"{n} jour{(n > 1 ? "s" : "")}";
            }
            return count.ToString("0.#", Fr) + (count >= 2 ? " jours" : " jour");
        }

        private static string N(string statut)
            => string.IsNullOrWhiteSpace(statut) ? "p" : statut.Trim().ToLower();
    }
}
