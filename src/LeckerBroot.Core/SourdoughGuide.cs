using System.Globalization;

namespace LeckerBroot.Core;

/// <summary>Führungsart des Sauerteigs. Die Namen werden als Text gespeichert – nur anhängen, nicht umbenennen.</summary>
public enum SourdoughMethod
{
    /// <summary>Detmolder Einstufenführung.</summary>
    Einstufig,
    /// <summary>Ältere Vorlage (fallende Temperatur), nur noch für bestehende Rezepte.</summary>
    FallendeTemperatur,
    BerlinerKurzsauer,
    /// <summary>Detmolder Dreistufenführung mit Grundsauer über Nacht.</summary>
    DetmolderDreistufig,
    Eigene,
    MonheimerSalzsauer,
    /// <summary>Klassische Dreistufenführung als Tagesführung (Grundsauer 6–10 h).</summary>
    Dreistufig,
}

/// <summary>Eine Sauerteigstufe. Der Anteil bezieht sich auf das gesamte Sauerteigmehl.</summary>
public class SourStage
{
    public string Name { get; set; } = "Sauerteig";

    /// <summary>Anteil am gesamten Sauerteigmehl in %.</summary>
    public double SharePercent { get; set; } = 100;

    public double Ta { get; set; } = 180;

    /// <summary>Temperatur in °C (bei fallender Führung: Starttemperatur).</summary>
    public double TemperatureC { get; set; } = 27;

    /// <summary>Zusatz zur Temperatur, z. B. „fallend auf Raumtemperatur“.</summary>
    public string TemperatureNote { get; set; } = "";

    /// <summary>Standzeit in Stunden.</summary>
    public double Hours { get; set; } = 18;

    /// <summary>Optionaler Text zur Dauer, z. B. „15–24 h“. Leer = aus Hours.</summary>
    public string HoursNote { get; set; } = "";

    /// <summary>Salz in % vom Mehl dieser Stufe (Monheimer Salzsauer: 2 %). Wird vom Hauptteig abgezogen.</summary>
    public double SaltPercent { get; set; }

    public string DurationText => string.IsNullOrWhiteSpace(HoursNote) ? $"{Fmt.N(Hours)} h" : HoursNote;

    public string TemperatureText => string.IsNullOrWhiteSpace(TemperatureNote)
        ? $"{Fmt.N(TemperatureC)} °C"
        : $"{Fmt.N(TemperatureC)} °C, {TemperatureNote}";

    public SourStage Copy() => (SourStage)MemberwiseClone();
}

/// <summary>Fachliche Werte einer Stufe: Bereich und Vorgabe.</summary>
public record StageSpec(
    string Name, double SharePercent,
    ValueRange Ta, double DefaultTa,
    ValueRange TemperatureC, double DefaultTemperatureC,
    ValueRange Hours, double DefaultHours,
    string Purpose, double SaltPercent = 0);

/// <summary>Eine Geschmacksvariante, die die Fachquelle selbst über einen Wert definiert.</summary>
public record MethodVariant(string Label, double StarterPercent);

/// <summary>Fachliche Vorlage einer Führung.</summary>
public record MethodSpec(
    SourdoughMethod Method,
    string Description,
    string Source,
    IReadOnlyList<StageSpec> Stages,
    ValueRange StarterPercent, double DefaultStarterPercent,
    string StarterNote = "",
    double MinRyeAcidPercent = 0,
    IReadOnlyList<MethodVariant>? Variants = null);

/// <summary>Wissen zur Sauerteigführung: Fachvorlagen, Reifezeit-Faustwert, Geschmacksanzeige.</summary>
public static class SourdoughGuide
{
    public static string Name(SourdoughMethod m) => m switch
    {
        SourdoughMethod.Einstufig => "Detmolder Einstufen",
        SourdoughMethod.BerlinerKurzsauer => "Berliner Kurzsauer",
        SourdoughMethod.MonheimerSalzsauer => "Monheimer Salzsauer",
        SourdoughMethod.Dreistufig => "Dreistufen (Tag)",
        SourdoughMethod.DetmolderDreistufig => "Detmolder Dreistufen",
        SourdoughMethod.FallendeTemperatur => "Fallende Temp. (alt)",
        _ => "Eigene",
    };

    /// <summary>Die Führungen, die zur Auswahl angeboten werden.</summary>
    public static readonly SourdoughMethod[] Offered =
    {
        SourdoughMethod.Einstufig, SourdoughMethod.BerlinerKurzsauer, SourdoughMethod.MonheimerSalzsauer,
        SourdoughMethod.Dreistufig, SourdoughMethod.DetmolderDreistufig, SourdoughMethod.Eigene,
    };

    private static ValueRange R(double min, double max) => new(min, max);

    /// <summary>Fachvorlage einer Führung, null bei „Eigene“ und der alten Vorlage.</summary>
    public static MethodSpec? Spec(SourdoughMethod m) => m switch
    {
        SourdoughMethod.Einstufig => new MethodSpec(m,
            "Die Einstufenführung des Handwerks: eher fest, warm und lange. Sie verzeiht viel (15–24 h). " +
            "Das Anstellgut steuert die Säure: 5 % mild, 7 % herzhaft, 10 % kräftig.",
            "ADB Lochham (BROTpro 03/2024); Brümmer, Detmold: TA 180, 26 °C, 18 h",
            new[]
            {
                new StageSpec("Sauerteig", 100, R(180, 210), 180, R(25, 30), 27, R(15, 24), 18,
                    "Säure, Aroma und Trieb in einer Stufe"),
            },
            R(5, 10), 7,
            Variants: new[] { new MethodVariant("mild", 5), new MethodVariant("herzhaft", 7), new MethodVariant("kräftig", 10) }),

        SourdoughMethod.BerlinerKurzsauer => new MethodSpec(m,
            "Warm und schnell (Pelshenke, Detmold 1942): 3–4 h bei 35 °C. Wenig Essigsäure, mild, wenig Triebkraft. " +
            "Deshalb 50–70 % des Roggenmehls versäuern und meist etwas Hefe in den Hauptteig. Die 35 °C müssen gehalten werden " +
            "(Gärbox, Backofen mit Licht).",
            "ADB Lochham (BROTpro 03/2024)",
            new[]
            {
                new StageSpec("Sauerteig", 100, R(190, 190), 190, R(34, 36), 35, R(3, 4), 3.5,
                    "schnelle Säuerung"),
            },
            R(20, 20), 20,
            MinRyeAcidPercent: 50),

        SourdoughMethod.MonheimerSalzsauer => new MethodSpec(m,
            "Mit 2 % Salz (vom Sauerteigmehl) angesetzt. Das Salz bremst die Mikroorganismen: Der Sauer reift gleichmäßig, " +
            "verträgt lange Standzeiten und schwankende Temperaturen – gut für zu Hause. Mild-aromatisch. " +
            "Das Salz wird beim Hauptteig abgezogen.",
            "ADB Lochham (BROTpro 03/2024): TA 200, 2 % Salz, 18–24 h",
            new[]
            {
                new StageSpec("Salzsauer", 100, R(200, 200), 200, R(20, 30), 25, R(18, 24), 20,
                    "Säure und Aroma, sehr standfest", SaltPercent: 2),
            },
            R(15, 25), 20,
            StarterNote: "Anstellgut: üblicher Richtwert, in den Fachquellen nicht genannt."),

        SourdoughMethod.Dreistufig => new MethodSpec(m,
            "Klassische Dreistufenführung an einem Tag: Anfrischsauer (Hefen), fester Grundsauer (Aroma, Essigsäure), " +
            "weicher warmer Vollsauer (Milchsäure, Trieb). Sehr aromatisch und triebstark, aber die Zeiten müssen passen.",
            "ADB Lochham (BROTpro 03/2024); Brümmer, Detmold: 6 h / 9 h / 3 h",
            new[]
            {
                new StageSpec("Anfrischsauer", 10, R(200, 240), 220, R(24, 26), 25, R(4, 6), 5, "Hefevermehrung"),
                new StageSpec("Grundsauer", 40, R(160, 180), 170, R(24, 27), 26, R(6, 10), 8, "Aroma, Essigsäure"),
                new StageSpec("Vollsauer", 50, R(180, 220), 190, R(29, 33), 30, R(3, 4), 3, "Milchsäure und Trieb"),
            },
            R(3, 6), 5,
            StarterNote: "Anstellgut in % vom gesamten Sauerteigmehl (≈ halb so viel wie Mehl im Anfrischsauer)."),

        SourdoughMethod.DetmolderDreistufig => new MethodSpec(m,
            "Detmolder Dreistufenführung mit Grundsauer über Nacht: sehr wenig Anstellgut, kurzer weicher Anfrischsauer, " +
            "fester Grundsauer 15–24 h, warmer weicher Vollsauer 3–4 h. Die Profi-Variante für volles Aroma und starken Trieb.",
            "Richemont Kompetenzzentrum (Pistor): Anfrischsauer TA 250, 5–6 h; Grundsauer TA 160–165, 15–24 h, 23–27 °C",
            new[]
            {
                new StageSpec("Anfrischsauer", 2, R(200, 250), 250, R(25, 26), 25, R(5, 6), 5.5, "Hefevermehrung"),
                new StageSpec("Grundsauer", 26, R(160, 165), 160, R(23, 27), 24, R(15, 24), 18, "Aroma, Essigsäure"),
                new StageSpec("Vollsauer", 72, R(180, 220), 200, R(29, 33), 31, R(3, 4), 3, "Milchsäure und Trieb"),
            },
            R(1, 2), 1,
            StarterNote: "Anstellgut in % vom gesamten Sauerteigmehl – im Anfrischsauer etwa halb so viel wie dessen Mehl."),

        _ => null,
    };

    public static string Describe(SourdoughMethod m) => Spec(m)?.Description ?? m switch
    {
        SourdoughMethod.FallendeTemperatur =>
            "Ältere Vorlage dieser App (warm ansetzen, bei Raumtemperatur abkühlen). Keine Fachvorlage – besser eine der anderen wählen.",
        _ => "Eigene Einstellungen – keine fachlichen Bereiche zum Vergleich.",
    };

    /// <summary>Stufen und Anstellgut-% einer Vorlage.</summary>
    public static (List<SourStage> Stages, double StarterPercent) Preset(SourdoughMethod m)
    {
        var spec = Spec(m) ?? Spec(SourdoughMethod.Einstufig)!;
        var stages = spec.Stages.Select(s => new SourStage
        {
            Name = s.Name,
            SharePercent = s.SharePercent,
            Ta = s.DefaultTa,
            TemperatureC = s.DefaultTemperatureC,
            Hours = s.DefaultHours,
            HoursNote = s.Hours.Min < s.Hours.Max ? $"{Fmt.N(s.Hours.Min)}–{Fmt.N(s.Hours.Max)} h" : "",
            SaltPercent = s.SaltPercent,
        }).ToList();
        return (stages, spec.DefaultStarterPercent);
    }

    /// <summary>Fachbereiche je Stufe – nur wenn die Stufenzahl zur Vorlage passt.</summary>
    public static StageSpec? StageSpecFor(SourdoughMethod m, int stageCount, int index)
    {
        var spec = Spec(m);
        if (spec == null || spec.Stages.Count != stageCount || index < 0 || index >= stageCount) return null;
        return spec.Stages[index];
    }

    /// <summary>Text für einen Bereich, z. B. „180–210“ oder „190“.</summary>
    public static string RangeText(ValueRange r) =>
        Math.Abs(r.Max - r.Min) < 0.001 ? Fmt.N(r.Min) : $"{Fmt.N(r.Min)}–{Fmt.N(r.Max)}";

    // ---------- Reifezeit (Faustwert) ----------

    // Anstellgut in % vom Mehl der Stufe → Stunden bei 25 °C, TA 200 (Folgestufen: vorige Stufe = „Anstellgut“).
    private static readonly (double Asg, double Hours)[] RipeningAt25 =
    {
        (1, 23), (2, 21), (5, 18), (10, 14), (20, 11), (30, 9), (50, 6.5), (100, 4.5),
    };

    public const double EstimateMinTemp = 18;
    public const double EstimateMaxTemp = 30;

    /// <summary>
    /// Grober Faustwert, ab wann eine Stufe reif ist. Fester (niedrigere TA) reift etwas langsamer,
    /// Salz im Sauer (Monheimer Salzsauer) bremst deutlich.
    /// Null außerhalb von 18–30 °C (dort passt die einfache Faustregel nicht).
    /// </summary>
    public static double? EstimateHours(double starterPercent, double temperatureC, double ta = 200, double saltPercent = 0)
    {
        if (temperatureC < EstimateMinTemp || temperatureC > EstimateMaxTemp || starterPercent <= 0) return null;
        var asg = Math.Clamp(starterPercent, RipeningAt25[0].Asg, RipeningAt25[^1].Asg);
        double baseHours = RipeningAt25[^1].Hours;
        for (var i = 0; i < RipeningAt25.Length - 1; i++)
        {
            var (a1, h1) = RipeningAt25[i];
            var (a2, h2) = RipeningAt25[i + 1];
            if (asg >= a1 && asg <= a2)
            {
                baseHours = h1 + (h2 - h1) * (asg - a1) / (a2 - a1);
                break;
            }
        }
        var firmness = 1 + Math.Clamp((200 - ta) / 200, -0.15, 0.25);
        var salt = 1 + 0.4 * Math.Clamp(saltPercent, 0, 3);
        // je 10 °C wärmer etwa halbe Zeit
        return baseHours * firmness * salt * Math.Pow(2, (25 - temperatureC) / 10);
    }

    /// <summary>
    /// Anstellgut in % vom Mehl der Stufe: 1. Stufe = Anstellgut (umgerechnet vom gesamten Sauerteigmehl
    /// auf das Mehl dieser Stufe), Folgestufen = gesamte vorige Stufe.
    /// </summary>
    private static double StageStarter(IReadOnlyList<SourStage> stages, int i, double starterPercent)
    {
        var total = stages.Sum(s => Math.Max(0, s.SharePercent));
        var share = Math.Max(0, stages[i].SharePercent);
        if (share <= 0 || total <= 0) return 100;
        if (i == 0) return starterPercent * total / share;
        double previous = 0;
        for (var j = 0; j < i; j++) previous += Math.Max(0, stages[j].SharePercent);
        return previous / share * 100;
    }

    /// <summary>Faustwert Reifezeit einer Stufe (Folgestufen: die vorige Stufe wirkt als Anstellgut).</summary>
    public static double? EstimateStageHours(IReadOnlyList<SourStage> stages, int index, double starterPercent)
    {
        if (index < 0 || index >= stages.Count) return null;
        var s = stages[index];
        return EstimateHours(StageStarter(stages, index, starterPercent), s.TemperatureC, s.Ta, s.SaltPercent);
    }

    // ---------- Geschmack ----------
    //
    // Der Geschmack wird nur angezeigt, nicht eingestellt. Drei Größen:
    // 1. Säuremenge: wie viel Mehl versäuert ist, welches Getreide (Roggen säuert stärker), welcher Mehltyp
    //    (dunkle Mehle und Vollkorn bilden mehr Säure) und wie reif der Sauer ist.
    // 2. Gefühlte Säure: Mineralstoffe ALLER Mehle im Brot puffern die Säure. Vollkorn bildet zwar mehr Säure,
    //    schmeckt aber milder (ADB: Säuregrad R997 / R1150 / Vollkorn 11,4 / 13 / 17, pH 3,9 / 4,1 / 4,4).
    // 3. Säurecharakter Milchsäure ↔ Essigsäure: vor allem die Temperatur (wirkt stärker als die TA, ADB),
    //    dann Teigfestigkeit und Standzeit. Salz im Sauer bremst und macht milder.
    // Dazu das Mehlaroma aus der ganzen Mehlmischung (Roggen, Vollkorn, dunkle Typen).
    // Alle Faktoren sind Schätzwerte für eine Tendenz, keine Messwerte.

    /// <summary>Wie stark ein Getreide im Sauerteig säuert (Roggen = 1).</summary>
    public static double GrainFactor(Grain g) => g switch
    {
        Grain.Roggen => 1.0,
        Grain.Dinkel => 0.7,
        Grain.Urgetreide => 0.65,
        Grain.Weizen => 0.6,
        _ => 0.7,
    };

    /// <summary>Mineralstoffe (Mehltyp): Typ 405 = 0,8 … Typ 1740 = 1,2, Vollkorn/Schrot = 1,2.</summary>
    public static double AshFactor(Ingredient flour)
    {
        if (Guidelines.IsWholeGrain(flour)) return 1.2;
        var digits = new string(flour.FlourType.Where(char.IsDigit).ToArray());
        if (!int.TryParse(digits, out var type) || type <= 0)
        {
            digits = new string(flour.Name.Where(char.IsDigit).ToArray());
            if (!int.TryParse(digits, out type) || type <= 0) return 1.0;
        }
        return 0.8 + Clamp01((type - 405) / 1335.0) * 0.4;
    }

    /// <summary>Pufferwirkung eines Mehls auf die gefühlte Säure (stärker als die Mehrbildung von Säure).</summary>
    public static double BufferFactor(Ingredient flour) => Math.Pow(AshFactor(flour), 2);

    /// <summary>
    /// Wie viel Säure die Führung bildet (1 = reif nach Faustwert). Unreif weniger, überreif mehr.
    /// Kurze warme Führungen (ab 32 °C, bis 5 h) bilden wenig Säure.
    /// </summary>
    public static double ProcessAcidFactor(IReadOnlyList<SourStage> stages, double starterPercent)
    {
        var total = stages.Sum(s => Math.Max(0, s.SharePercent));
        if (total <= 0) return 1;
        double f = 0;
        for (var i = 0; i < stages.Count; i++)
        {
            var s = stages[i];
            var w = Math.Max(0, s.SharePercent) / total;
            double fi;
            if (s.TemperatureC >= 32 && s.Hours <= 5)
            {
                fi = 0.7;
            }
            else
            {
                var est = EstimateHours(StageStarter(stages, i, starterPercent), s.TemperatureC, s.Ta, s.SaltPercent);
                var ratio = est is double e && e > 0 ? s.Hours / e : 1;
                fi = Math.Clamp(0.75 + 0.25 * ratio, 0.7, 1.3);
            }
            f += w * fi;
        }
        return f;
    }

    /// <summary>
    /// Säurecharakter 0 (mild, milchsauer) bis 1 (herb, essigbetont) aus Temperatur, TA, Zeit und Salz.
    /// Mehrstufige Führungen werden nach Mehlanteil gewichtet.
    /// </summary>
    public static double CharacterScore(IReadOnlyList<SourStage> stages)
    {
        if (stages.Count == 0) return 0.5;
        var shareSum = stages.Sum(s => Math.Max(0, s.SharePercent));
        if (shareSum <= 0) return 0.5;
        double c = 0;
        foreach (var s in stages)
        {
            var w = Math.Max(0, s.SharePercent) / shareSum;
            var temp = Clamp01((35 - s.TemperatureC) / 15);   // 35 °C mild … 20 °C herb
            var ta = Clamp01((230 - s.Ta) / 80);              // TA 230 mild … 150 herb
            var time = Clamp01((s.Hours - 3) / 21);           // 3 h … 24 h
            var stage = 0.55 * temp + 0.25 * ta + 0.20 * time;
            if (s.SaltPercent > 0) stage -= 0.08;
            c += w * stage;
        }
        return Clamp01(c);
    }

    /// <summary>Ein Sauerteig als Eingabe für die Geschmacksanzeige.</summary>
    public sealed class SourInput
    {
        public string Name { get; set; } = "Sauerteig";
        public Ingredient? Flour { get; set; }
        public double AcidificationPercent { get; set; }
        public List<SourStage> Stages { get; set; } = new();
        public double StarterPercent { get; set; }

        public SourInput Copy() => new()
        {
            Name = Name, Flour = Flour, AcidificationPercent = AcidificationPercent,
            StarterPercent = StarterPercent, Stages = Stages.Select(s => s.Copy()).ToList(),
        };
    }

    public static List<SourInput> Inputs(RecipeDesign d)
    {
        var list = new List<SourInput>();
        if (d.UseSourdough && d.AcidificationPercent > 0)
        {
            var stages = d.EffectiveSourStages();
            var flour = d.ResolveSourdoughFlour();
            var name = stages.Count > 1 ? "Sauerteig (mehrstufig)" : (string.IsNullOrWhiteSpace(stages[0].Name) ? "Sauerteig" : stages[0].Name);
            if (flour != null) name += $" – {Names.Display(flour)}";
            list.Add(new SourInput { Name = name, Flour = flour, AcidificationPercent = d.AcidificationPercent, Stages = stages, StarterPercent = d.StarterPercent });
        }
        // Nur ein Weizensauerteig trägt zur Säure bei; Poolish und Biga erscheinen als Hinweis.
        if (d.Second.Use && d.Second.IsSour && d.Second.AcidificationPercent > 0)
        {
            var flour = d.ResolveSecondFlour();
            var name = string.IsNullOrWhiteSpace(d.Second.Stage.Name) ? WheatPreGuide.Name(d.Second.Kind) : d.Second.Stage.Name;
            if (flour != null) name += $" – {Names.Display(flour)}";
            list.Add(new SourInput { Name = name, Flour = flour, AcidificationPercent = d.Second.AcidificationPercent, Stages = new List<SourStage> { d.Second.Stage }, StarterPercent = d.Second.StarterPercent });
        }
        return list;
    }

    /// <summary>Erwartetes Geschmacksprofil des ganzen Brotes (Sauerteige und alle Mehle der Mischung).</summary>
    public static FlavorProfile Profile(RecipeDesign d, bool withHints = false)
    {
        var inputs = Inputs(d);
        var profile = Compute(inputs, d);
        if (withHints && profile.HasSourdough)
            AddHints(profile, inputs, d);
        return profile;
    }

    private static FlavorProfile Compute(List<SourInput> inputs, RecipeDesign d)
    {
        var profile = new FlavorProfile();
        var mix = d.Flours.Where(f => f.Percent > 0).ToList();
        var mixSum = mix.Sum(f => f.Percent);

        // Mehlaroma und Puffer aus der ganzen Mischung
        double buffer = 1, rye = 0, whole = 0, dark = 0;
        if (mixSum > 0)
        {
            buffer = mix.Sum(f => f.Percent / mixSum * BufferFactor(f.Flour));
            rye = mix.Where(f => f.Flour.Grain == Grain.Roggen).Sum(f => f.Percent) / mixSum;
            whole = mix.Where(f => Guidelines.IsWholeGrain(f.Flour)).Sum(f => f.Percent) / mixSum;
            dark = mix.Sum(f => f.Percent / mixSum * Clamp01((AshFactor(f.Flour) - 0.8) / 0.4));
        }
        profile.HasFlours = mixSum > 0;
        profile.Aroma = Clamp01(0.55 * rye + 0.25 * whole + 0.20 * dark);

        // Säure aus den Sauerteigen
        var parts = new List<(string Name, double Acid, double Character)>();
        foreach (var s in inputs)
        {
            var acid = s.AcidificationPercent / 100
                       * (s.Flour != null ? GrainFactor(s.Flour.Grain) * AshFactor(s.Flour) : 1)
                       * ProcessAcidFactor(s.Stages, s.StarterPercent);
            parts.Add((s.Name, acid, CharacterScore(s.Stages)));
        }
        var totalAcid = parts.Sum(p => p.Acid);
        if (totalAcid > 0)
        {
            profile.HasSourdough = true;
            profile.Acidity = Clamp01(totalAcid / Math.Max(0.5, buffer) / AcidReference);
            profile.Character = Clamp01(parts.Sum(p => p.Acid * p.Character) / totalAcid);
            foreach (var p in parts)
                profile.Contributions.Add(new FlavorContribution(p.Name, p.Acid / totalAcid * 100, p.Character));
        }

        // Hinweise zum Mehl und zu den Vorstufen
        if (whole > 0.3)
            profile.Notes.Add("Vollkorn bildet mehr Säure, puffert sie aber auch – schmeckt milder als die Säuremenge vermuten lässt.");
        else if (dark > 0.6 && rye > 0.5)
            profile.Notes.Add("Dunkle Roggenmehle puffern die Säure – runder als ein Brot aus hellem Roggenmehl (Typ 997).");
        else if (rye > 0.5 && dark < 0.45)
            profile.Notes.Add("Helles Roggenmehl puffert wenig – die Säure kommt deutlicher durch.");
        if (rye < 0.5 && profile.HasSourdough)
            profile.Notes.Add("Der hohe Weizen-/Dinkelanteil im Hauptteig macht das Brot heller und milder im Aroma.");
        if (d.UseScald)
            profile.Notes.Add("Brühstück: saftiger, leicht süßlich, verlängert die Frischhaltung.");
        var preKind = d.Second.Use && d.Second.AcidificationPercent > 0 ? d.Second.Kind : (WheatPreKind?)null;
        if (d.UsePoolish || preKind == WheatPreKind.Poolish)
            profile.Notes.Add("Poolish: mehr Weizenaroma, feine Säure, offenere Krume.");
        if (preKind == WheatPreKind.Biga)
            profile.Notes.Add("Biga: kräftiges, leicht nussiges Weizenaroma und mehr Teigstand.");
        if (d.UseSoaker)
            profile.Notes.Add("Saaten bringen nussige Röstaromen.");
        return profile;
    }

    private static void AddHints(FlavorProfile baseline, List<SourInput> inputs, RecipeDesign d)
    {
        if (inputs.Count == 0) return;
        var first = inputs[0];
        if (first.Stages.Count == 0) return;
        // Die Stufe mit dem größten Mehlanteil prägt den Charakter am stärksten.
        var main = 0;
        for (var i = 1; i < first.Stages.Count; i++)
            if (first.Stages[i].SharePercent > first.Stages[main].SharePercent) main = i;
        var stageName = first.Stages.Count > 1 ? first.Stages[main].Name : "Sauerteig";

        void Try(string label, Action<SourInput> change)
        {
            var copy = inputs.Select(x => x.Copy()).ToList();
            change(copy[0]);
            var p = Compute(copy, d);
            var dA = p.Acidity - baseline.Acidity;
            var dC = p.Character - baseline.Character;
            var effects = new List<string>();
            if (dA > 0.02) effects.Add("säuerlicher");
            else if (dA < -0.02) effects.Add("weniger sauer");
            if (dC > 0.02) effects.Add("herber (mehr Essigsäure)");
            else if (dC < -0.02) effects.Add("milder (mehr Milchsäure)");
            if (effects.Count > 0)
                baseline.Hints.Add(new FlavorHint(label, string.Join(", ", effects)));
        }

        var st = first.Stages[main];
        Try($"{stageName} 3 °C kühler", s => s.Stages[main].TemperatureC -= 3);
        Try($"{stageName} 3 °C wärmer", s => s.Stages[main].TemperatureC += 3);
        Try($"{stageName} fester (TA {Fmt.N(st.Ta - 20)})", s => s.Stages[main].Ta -= 20);
        Try($"{stageName} weicher (TA {Fmt.N(st.Ta + 20)})", s => s.Stages[main].Ta += 20);
        Try($"{stageName} 4 h länger", s => s.Stages[main].Hours += 4);
        if (first.StarterPercent > 1)
            Try($"Anstellgut halbiert ({Fmt.P(first.StarterPercent / 2)})", s => s.StarterPercent /= 2);
        Try($"Versäuerung +5 Punkte ({Fmt.P(first.AcidificationPercent + 5)})", s => s.AcidificationPercent += 5);
        if (first.AcidificationPercent > 10)
            Try($"Versäuerung −5 Punkte ({Fmt.P(first.AcidificationPercent - 5)})", s => s.AcidificationPercent -= 5);
    }

    /// <summary>Säure-Index für „sehr sauer“. Roggenbrot (Typ 1150, 42 %) ≈ 0,65, Roggenmischbrot 70/30 ≈ 0,55.</summary>
    public const double AcidReference = 0.65;

    public static string AcidityText(double a) => a switch
    {
        < 0.20 => "kaum säuerlich",
        < 0.40 => "leicht säuerlich",
        < 0.60 => "deutlich säuerlich",
        < 0.85 => "kräftig säuerlich",
        _ => "sehr sauer",
    };

    public static string CharacterText(double c) => c switch
    {
        < 0.25 => "sehr mild (milchsauer)",
        < 0.45 => "mild",
        < 0.62 => "ausgewogen",
        < 0.80 => "herb (mehr Essigsäure)",
        _ => "scharf-säuerlich (essigbetont)",
    };

    public static string AromaText(double a) => a switch
    {
        < 0.20 => "hell, mild",
        < 0.40 => "leicht kernig",
        < 0.60 => "würzig",
        < 0.80 => "kräftig-würzig",
        _ => "sehr kräftig, herzhaft",
    };

    private static double Clamp01(double v) => Math.Clamp(v, 0, 1);

    /// <summary>Zahl für CSS (immer mit Punkt).</summary>
    public static string Css(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
}

/// <summary>Anteil eines Sauerteigs an der Gesamtsäure.</summary>
public readonly record struct FlavorContribution(string Name, double AcidSharePercent, double Character);

/// <summary>Was eine Änderung am Geschmack bewirken würde (nur Anzeige).</summary>
public readonly record struct FlavorHint(string Change, string Effect);

/// <summary>Erwartetes Geschmacksprofil des Brotes.</summary>
public class FlavorProfile
{
    public bool HasSourdough { get; set; }
    public bool HasFlours { get; set; }

    /// <summary>Gefühlte Säure: 0 = kaum säuerlich … 1 = sehr sauer.</summary>
    public double Acidity { get; set; }

    /// <summary>0 = mild-milchsauer … 1 = scharf-essigsauer.</summary>
    public double Character { get; set; } = 0.5;

    /// <summary>Mehlaroma: 0 = hell, mild … 1 = kräftig, herzhaft.</summary>
    public double Aroma { get; set; }

    public List<FlavorContribution> Contributions { get; } = new();
    public List<string> Notes { get; } = new();
    public List<FlavorHint> Hints { get; } = new();

    public string AcidityText => HasSourdough ? SourdoughGuide.AcidityText(Acidity) : "nicht säuerlich";
    public string CharacterText => HasSourdough ? SourdoughGuide.CharacterText(Character) : "–";
    public string AromaText => SourdoughGuide.AromaText(Aroma);

    public string Summary => HasSourdough
        ? $"{AcidityText}, {CharacterText} · Mehl {AromaText}"
        : $"nicht säuerlich · Mehl {AromaText}";
}
