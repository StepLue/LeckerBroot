namespace LeckerBroot.Core;

/// <summary>Ein Wertebereich mit Vorschlagswert.</summary>
public readonly record struct ValueRange(double Min, double Max)
{
    public double Mid => Math.Round((Min + Max) / 2, 1);
    public bool Contains(double value) => value >= Min - 0.0001 && value <= Max + 0.0001;
}

/// <summary>
/// Richtwerte, abgeglichen mit Fachquellen außerhalb der Hobbybäckerei (Stand 12/2026):
/// ADB Lochham (BROTpro 03/2024), GMF/Verband der Mühlen „Lernfeld Vorteige“, IREKS Backakademie
/// (brot+backwaren, nach Brandt &amp; Gänzle 2006), Europa-Lehrmittel „Arbeitsheft Produktion“,
/// Leitsätze für Brot und Kleingebäck.
/// </summary>
public static class Guidelines
{
    /// <summary>
    /// Einordnung nach Roggenanteil (0..1) gemäß Leitsätzen für Brot und Kleingebäck:
    /// Roggen-/Weizenbrot ab 90 %, Roggen-/Weizenmischbrot über 50 bis unter 90 %, genau 50 : 50 = Mischbrot.
    /// </summary>
    public static BreadType Classify(double ryeShare, double totalFlour)
    {
        if (totalFlour <= 0) return BreadType.Unbekannt;
        const double eps = 0.005;   // Rundung: 49,6–50,4 % gilt als 50 : 50
        var wheatShare = 1 - ryeShare;
        if (ryeShare >= 0.90 - eps / 10) return BreadType.Roggenbrot;
        if (wheatShare >= 0.90 - eps / 10) return BreadType.Weizenbrot;
        if (ryeShare > 0.50 + eps) return BreadType.Roggenmischbrot;
        if (wheatShare > 0.50 + eps) return BreadType.Weizenmischbrot;
        return BreadType.Mischbrot;
    }

    /// <summary>
    /// Versäuerung in % vom Gesamtmehl. Abgeleitet aus dem Anteil des Roggenmehls, der fachlich
    /// versäuert wird (mittlere Säuerung, siehe <see cref="MinRyeAcidificationPercent"/>), umgerechnet
    /// auf den typischen Roggenanteil der Brotart. Beispiel IREKS: Roggenmischbrot 70/30 → 36 % vom Gesamtmehl.
    /// </summary>
    public static ValueRange Acidification(BreadType type) => type switch
    {
        BreadType.Roggenbrot => new ValueRange(35, 50),
        BreadType.Roggenmischbrot => new ValueRange(30, 42),
        BreadType.Mischbrot => new ValueRange(27, 33),
        BreadType.Weizenmischbrot => new ValueRange(15, 28),
        BreadType.Weizenbrot => new ValueRange(10, 20),
        _ => new ValueRange(10, 50),
    };

    // Roggenanteil → zu versäuernder Anteil des Roggenmehls (mittlere Säuerung).
    // Fachlich: Roggenbrot ca. 40 %, Roggenmischbrot ca. 50 % (IREKS nach Brandt & Gänzle), je weniger Roggen,
    // desto größer der versäuerte Anteil (Weizenmischbrote bis 100 %).
    private static readonly (double RyeShare, double MinPercentOfRye)[] RyeAcidCurve =
    {
        (0.10, 100), (0.20, 90), (0.30, 80), (0.40, 70), (0.50, 60), (0.60, 55), (0.70, 50), (0.80, 45), (0.90, 42), (1.00, 40),
    };

    /// <summary>Spielraum nach unten bei modernen, enzymarmen Roggenmehlen (Prozentpunkte vom Roggen).</summary>
    public const double RyeAcidTolerance = 5;

    /// <summary>
    /// Wie viel Prozent des Roggenmehls im Sauerteig stecken sollten, damit genug Säure
    /// die roggeneigenen Enzyme (Amylase) hemmt. Je weniger Roggen im Brot, desto größer der Anteil.
    /// Kurze, warme Führungen (Berliner Kurzsauer) bilden wenig Säure und brauchen 50–70 % (ADB).
    /// </summary>
    public static double MinRyeAcidificationPercent(double ryeShare, bool shortWarmMethod = false)
    {
        var x = Math.Clamp(ryeShare, RyeAcidCurve[0].RyeShare, RyeAcidCurve[^1].RyeShare);
        double v = RyeAcidCurve[^1].MinPercentOfRye;
        for (var i = 0; i < RyeAcidCurve.Length - 1; i++)
        {
            var (x1, y1) = RyeAcidCurve[i];
            var (x2, y2) = RyeAcidCurve[i + 1];
            if (x >= x1 && x <= x2)
            {
                v = y1 + (y2 - y1) * (x - x1) / (x2 - x1);
                break;
            }
        }
        return shortWarmMethod ? Math.Max(v, 50) : v;
    }

    /// <summary>Vollkorn oder Schrot (am Mehltyp oder Namen erkannt).</summary>
    public static bool IsWholeGrain(Ingredient i)
    {
        var text = (i.FlourType + " " + i.Name).ToLowerInvariant();
        return text.Contains("voll") || text.Contains("schrot");
    }

    /// <summary>
    /// Übliche Teigausbeute für helle Handelsmehle (Europa-Lehrmittel: Roggenbrot 175–178,
    /// Roggenmischbrot 172–176, Weizenmischbrot 166–170). Vollkorn und Schrot binden mehr Wasser:
    /// der Bereich verschiebt sich anteilig um bis zu 10 Punkte nach oben.
    /// </summary>
    public static ValueRange Ta(BreadType type, double wholeGrainShare = 0)
    {
        var r = type switch
        {
            BreadType.Roggenbrot => new ValueRange(175, 180),
            BreadType.Roggenmischbrot => new ValueRange(172, 176),
            BreadType.Mischbrot => new ValueRange(169, 174),
            BreadType.Weizenmischbrot => new ValueRange(166, 170),
            BreadType.Weizenbrot => new ValueRange(160, 168),
            _ => new ValueRange(160, 180),
        };
        var shift = Math.Round(10 * Math.Clamp(wholeGrainShare, 0, 1));
        return new ValueRange(r.Min + shift, r.Max + shift);
    }

    /// <summary>Säuregrad im fertigen Brot (IREKS-Kompendium) – Orientierung für den Geschmack.</summary>
    public static ValueRange BreadAcidityDegree(BreadType type) => type switch
    {
        BreadType.Roggenbrot => new ValueRange(8, 10),
        BreadType.Roggenmischbrot => new ValueRange(7, 9),
        BreadType.Mischbrot => new ValueRange(6.5, 8.5),
        BreadType.Weizenmischbrot => new ValueRange(6, 8),
        BreadType.Weizenbrot => new ValueRange(4, 6),
        _ => new ValueRange(4, 10),
    };

    /// <summary>
    /// Richtwert Teig (g) je Liter Kastenform-Volumen, offen gebacken. Luftige Weizenbrote brauchen
    /// weniger Teig pro Liter als dichte Roggen- und Vollkornbrote. Am besten pro Rezept einstellen.
    /// </summary>
    public static double PanDoughPerLiter(BreadType type) => type switch
    {
        BreadType.Roggenbrot => 600,
        BreadType.Roggenmischbrot => 550,
        BreadType.Mischbrot => 500,
        BreadType.Weizenmischbrot => 450,
        BreadType.Weizenbrot => 400,
        _ => 500,
    };

    public static readonly ValueRange SaltPercent = new(1.6, 2.3);
    public static readonly ValueRange SaltPercentTypical = new(1.8, 2.0);

    /// <summary>
    /// Ab diesem Roggenanteil gilt Säuerung laut Fachliteratur als nötig. IREKS weist darauf hin,
    /// dass sich auch reine Roggenteige ohne Säure lockern lassen (Brühstück, Enzymsteuerung) –
    /// die App bleibt bei der klassischen Regel.
    /// </summary>
    public const double RyeNeedsSourdough = 0.20;
}

/// <summary>Deutsche Anzeigenamen für die Aufzählungen.</summary>
public static class Names
{
    public static string Of(IngredientKind k) => k switch
    {
        IngredientKind.Mehl => "Mehl",
        IngredientKind.Fluessigkeit => "Flüssigkeit",
        IngredientKind.Salz => "Salz",
        IngredientKind.Hefe => "Hefe",
        IngredientKind.Anstellgut => "Anstellgut",
        IngredientKind.Saaten => "Saaten / Körner",
        _ => "Sonstiges",
    };

    public static string Of(Grain g) => g switch
    {
        Grain.Keins => "–",
        Grain.Weizen => "Weizen",
        Grain.Roggen => "Roggen",
        Grain.Dinkel => "Dinkel",
        Grain.Urgetreide => "Urgetreide",
        _ => "Sonstiges",
    };

    public static string Of(StageType t) => t switch
    {
        StageType.Sauerteig => "Sauerteig",
        StageType.Vorteig => "Vorteig",
        StageType.Quellstueck => "Quellstück",
        StageType.Bruehstueck => "Brühstück",
        StageType.Kochstueck => "Kochstück",
        StageType.Hauptteig => "Hauptteig",
        _ => "Sonstiges",
    };

    public static string Of(Leavening l) => l switch
    {
        Leavening.Roggensauerteig => "Roggensauerteig",
        Leavening.Weizensauerteig => "Weizensauerteig",
        Leavening.ExotenSauerteig => "Exoten-Sauerteig",
        Leavening.Hefe => "Hefe",
        _ => "Sauerteig + Hefe",
    };

    public static string Of(BreadType b) => b switch
    {
        BreadType.Roggenbrot => "Roggenbrot",
        BreadType.Roggenmischbrot => "Roggenmischbrot",
        BreadType.Mischbrot => "Mischbrot",
        BreadType.Weizenmischbrot => "Weizenmischbrot",
        BreadType.Weizenbrot => "Weizenbrot",
        _ => "–",
    };

    /// <summary>Anzeigename einer Zutat inkl. Mehltyp.</summary>
    public static string Display(Ingredient i) =>
        string.IsNullOrWhiteSpace(i.FlourType) || i.Name.Contains(i.FlourType, StringComparison.OrdinalIgnoreCase)
            ? i.Name
            : $"{i.Name} {i.FlourType}";
}
