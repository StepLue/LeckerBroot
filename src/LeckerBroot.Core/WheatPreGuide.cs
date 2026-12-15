namespace LeckerBroot.Core;

/// <summary>Art der Vorstufe für den Weizenanteil. Die Namen werden als Text gespeichert – nur anhängen, nicht umbenennen.</summary>
public enum WheatPreKind
{
    /// <summary>Weizensauerteig (flüssig oder fest). Standard, damit ältere „zweite Sauerteige“ so bleiben.</summary>
    Weizensauer,
    Poolish,
    Biga,
}

/// <summary>Vorschlag für die Vorstufe je Brotart.</summary>
/// <param name="Sensible">false = bei dieser Brotart kaum sinnvoll.</param>
/// <param name="Suggested">Vorschlag der App (null = keiner).</param>
/// <param name="Range">Mehl der Vorstufe in % vom Gesamtmehl – Erfahrungswert, keine Fachquelle.</param>
public record WheatPreAdvice(bool Sensible, WheatPreKind? Suggested, ValueRange? Range, string Text);

/// <summary>
/// Vorstufe für den Weizenanteil (ADB: bei Mischbroten den Weizenanteil eigens führen – Weizensauerteig
/// oder Vorteig für den Weizen, Roggensauerteig für den Roggen). Die Dosierung ist ein Erfahrungswert.
/// </summary>
public static class WheatPreGuide
{
    public static readonly WheatPreKind[] Kinds = { WheatPreKind.Poolish, WheatPreKind.Biga, WheatPreKind.Weizensauer };

    public static string Name(WheatPreKind k) => k switch
    {
        WheatPreKind.Weizensauer => "Weizensauerteig",
        WheatPreKind.Poolish => "Poolish",
        WheatPreKind.Biga => "Biga",
        _ => "Vorstufe",
    };

    /// <summary>Mehl der Vorstufe in % vom Gesamtmehl für Mischbrote – Erfahrungswert.</summary>
    public static readonly ValueRange ExperienceRange = new(10, 25);

    /// <summary>Weizenbrot: etwas mehr (GMF nennt für Poolish ca. 30 % des Mehls) – Bereich als Erfahrungswert.</summary>
    public static readonly ValueRange WheatBreadRange = new(20, 40);

    /// <summary>Anteil aller Nicht-Roggen-Mehle (Weizen, Dinkel, Urgetreide) an der Mischung in %.</summary>
    public static double WheatSharePercent(RecipeDesign d)
    {
        var sum = d.Flours.Sum(f => Math.Max(0, f.Percent));
        if (sum <= 0) return 0;
        var nonRye = d.Flours.Where(f => f.Flour.Grain != Grain.Roggen).Sum(f => Math.Max(0, f.Percent));
        return nonRye / sum * 100;
    }

    public static WheatPreAdvice Advice(RecipeDesign d)
    {
        var wheat = WheatSharePercent(d);
        return d.BreadType switch
        {
            BreadType.Roggenbrot => new WheatPreAdvice(false, null, null,
                $"Roggenbrot (Weizenanteil {Fmt.P(Math.Round(wheat))}): eine eigene Weizenvorstufe ist kaum sinnvoll – der Roggensauerteig trägt das Brot."),
            BreadType.Roggenmischbrot => new WheatPreAdvice(true, WheatPreKind.Poolish, ExperienceRange,
                "Roggenmischbrot: Der Roggensauerteig bleibt die Hauptsache. Ein Poolish für einen Teil des Weizens bringt Weizenaroma " +
                "und eine lockerere Krume, ein Weizensauerteig macht milder."),
            BreadType.Mischbrot => new WheatPreAdvice(true, WheatPreKind.Weizensauer, ExperienceRange,
                "Mischbrot: Den Weizenanteil eigens führen (ADB) – Weizensauerteig für milde Säure und Lockerung, " +
                "Roggensauerteig für den Roggen. Alternativ ein Poolish für mehr Weizenaroma."),
            BreadType.Weizenmischbrot => new WheatPreAdvice(true, WheatPreKind.Weizensauer, ExperienceRange,
                "Weizenmischbrot: Weizensauerteig für den Weizen, Roggensauerteig für den kleinen Roggenanteil (ADB). " +
                "Alternativ Poolish oder Biga."),
            BreadType.Weizenbrot => new WheatPreAdvice(true, WheatPreKind.Poolish, WheatBreadRange,
                "Weizenbrot: Poolish (weich, viel Aroma, offene Krume) oder Biga (fest, mehr Stand, kräftigeres Aroma). " +
                "GMF nennt für Poolish ca. 30 % des Mehls."),
            _ => new WheatPreAdvice(true, null, ExperienceRange, "Zuerst in Schritt 2 die Mehlmischung festlegen."),
        };
    }

    /// <summary>Vorschlag Mehlanteil der Vorstufe (% vom Gesamtmehl): Mitte des Bereichs, höchstens der Weizenanteil.</summary>
    public static double SuggestedPercent(WheatPreAdvice advice, double wheatSharePercent)
    {
        var mid = advice.Range is ValueRange r
            ? Math.Round(r.Mid / 5, MidpointRounding.AwayFromZero) * 5
            : 10;
        return Math.Max(0, Math.Min(mid, Math.Floor(wheatSharePercent)));
    }

    /// <summary>Wechselt die Art und setzt die Werte der Vorlage. Ein selbst vergebener Name bleibt erhalten.</summary>
    public static void ApplyKind(SecondSourdough s, WheatPreKind kind)
    {
        var defaultName = string.IsNullOrWhiteSpace(s.Stage.Name)
                          || s.Stage.Name == "Sauerteig 2"
                          || Kinds.Any(k => Name(k) == s.Stage.Name);
        s.Kind = kind;
        if (defaultName) s.Stage.Name = Name(kind);

        var st = s.Stage;
        st.SharePercent = 100;
        st.TemperatureNote = "";
        st.SaltPercent = 0;
        switch (kind)
        {
            case WheatPreKind.Weizensauer:
                st.Ta = 200; st.TemperatureC = 26; st.Hours = 12; st.HoursNote = "10–14 h";
                s.StarterPercent = 10;
                break;
            case WheatPreKind.Poolish:
                s.YeastPercent = 0.5;
                st.Ta = 200; st.TemperatureC = 21; st.Hours = Planning.PoolishHours(s.YeastPercent); st.HoursNote = "";
                break;
            case WheatPreKind.Biga:
                s.YeastPercent = 1;
                st.Ta = 155; st.TemperatureC = 17; st.Hours = 14; st.HoursNote = "12–16 h";
                break;
        }
    }

    /// <summary>Hinweis mit Richtwerten und Herkunft der Werte.</summary>
    public static string Hint(SecondSourdough s) => s.Kind switch
    {
        WheatPreKind.Poolish =>
            $"Poolish (GMF): TA 200, Hefe 0,5–1 % vom Poolish-Mehl, lange Führung über Nacht 0,1–0,3 %. " +
            $"Faustwert bei ca. 20–22 °C mit {Fmt.P(s.YeastPercent)} Hefe: ca. {Fmt.N(Planning.PoolishHours(s.YeastPercent))} h. " +
            "Bringt Weizenaroma, feine Säure und eine offene Krume.",
        WheatPreKind.Biga =>
            "Biga (Erfahrungswerte, keine Fachquelle in der App): fest, TA 150–160, Hefe 0,5–1 %, 16–18 °C, 12–16 h. " +
            "Gibt dem Teig Stand und ein kräftiges, leicht nussiges Aroma.",
        _ =>
            "Weizensauerteig (Erfahrungswerte): flüssig TA 200, ca. 26 °C, 10–14 h, Anstellgut ca. 10 % – " +
            "oder fest (Lievito Madre) TA 150, 3–4 h, Anstellgut ca. 30 %. Milde Säure und Lockerung.",
    };

    public static string Instructions(SecondSourdough s) => s.Kind switch
    {
        WheatPreKind.Poolish => "Hefe im Wasser auflösen, Mehl einrühren, abgedeckt reifen lassen.",
        WheatPreKind.Biga => "Hefe im Wasser auflösen, mit dem Mehl nur grob zu einem krümeligen Teig vermengen (nicht kneten), abgedeckt kühl reifen lassen.",
        _ => $"Alle Zutaten verrühren (TA {Fmt.N(s.Stage.Ta)}), abgedeckt reifen lassen.",
    };

    /// <summary>
    /// Ältere Entwürfe: der Poolish aus Schritt 5 wird zur Vorstufe für den Weizenanteil.
    /// Hatte das Rezept schon einen zweiten Sauerteig, bleibt der Poolish unverändert in Schritt 5.
    /// </summary>
    public static void MigrateLegacyPoolish(RecipeDesign d)
    {
        if (!d.UsePoolish || d.Second.Use) return;
        d.Second.Use = true;
        d.Second.Kind = WheatPreKind.Poolish;
        d.Second.Flour = d.PoolishFlour;
        d.Second.AcidificationPercent = d.PoolishPercent;
        d.Second.YeastPercent = d.PoolishYeastPercent;
        d.Second.Stage = new SourStage
        {
            Name = "Poolish", SharePercent = 100, Ta = 200, TemperatureC = 21,
            Hours = Planning.PoolishHours(d.PoolishYeastPercent), HoursNote = "",
        };
        d.UsePoolish = false;
    }
}
