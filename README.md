# LeckerBroot – Phase 1

Web-App (Blazor WebAssembly, C#) für Rezepte und Rezeptentwicklung. Läuft im Browser am PC
und später auf dem iPad als App auf dem Home-Bildschirm.

## Aufbau

```
LeckerBroot.slnx                 Projektmappe (in Visual Studio öffnen)
src/LeckerBroot.Core/            Rechenlogik – unabhängig von der Oberfläche
    Models.cs                    Zutat, Stufe, Rezept, Einstellungen
    Guidelines.cs                Richtwerte (Brotart, Versäuerung, TA, Salz) + deutsche Namen
    RecipeCalculator.cs          Kennzahlen: Gesamtmehl, TA, Versäuerung, Bäcker-%, Hinweise
    RecipeDesigner.cs            Rezept-Assistent Schritte 1–6 → Grammangaben je Stufe
    SourdoughGuide.cs            Fachvorlagen der Führungen, Geschmacksanzeige, Reifezeit-Faustwert
    WheatPreGuide.cs             Vorstufe für den Weizenanteil: Poolish, Biga, Weizensauer, Vorschlag je Brotart
    SeedData.cs                  Startzutaten + Beispielrezept
src/LeckerBroot.App/             Oberfläche
    Pages/                       Start, Rezepte, Rezeptansicht, Bearbeiten, Assistent, Zutaten, Sicherung
    Components/                  Stufen-Tabelle, Kennzahlen, Zutatenauswahl
    Services/AppStore.cs         Speichern im Browser (localStorage), Export/Import
    wwwroot/                     index.html, CSS, Icons, Offline-Unterstützung (Service Worker)
```

## Starten am PC

Voraussetzung: **Visual Studio 2026** (Workload „ASP.NET und Webentwicklung“) – bringt .NET 10 mit.
Alternativ das .NET 10 SDK und Visual Studio Code.

1. `LeckerBroot.slnx` öffnen.
2. `LeckerBroot.App` als Startprojekt festlegen.
3. F5 → der Browser öffnet `http://localhost:5080`.

Oder im Terminal:

```
cd src/LeckerBroot.App
dotnet run
```

Beim ersten Start legt die App die Grundzutaten und das Beispielrezept „Roggenmischbrot“ an.

## Wichtige Rechenregeln

- Alle Mengen intern als Gramm einer Referenzmenge; Bäcker-% = Gramm ÷ Gesamtmehl × 100.
- Teig gesamt = Anzahl × Stückgewicht ÷ (1 − Backverlust).
- Gesamtmehl = Teig ÷ (TA/100 + Σ Zusätze in % + Anstellgut-Anteil + Quellstück).
- **Versäuerung bezieht sich auf das Gesamtmehl.**
- Anstellgut zählt standardmäßig *nicht* zu Gesamtmehl/TA (umschaltbar unter „Zutaten“).
- Wasser im Quellstück zählt nicht zur TA, Wasser im Brühstück schon.
- Vorstufe für den Weizenanteil (Schritt 4, optional, auch ohne Roggensauerteig): Poolish, Biga oder Weizensauerteig.
  Mehl in % vom Gesamtmehl, höchstens der Weizen-/Dinkelanteil der Mischung. Vorschlag je Brotart (bei Roggenbrot kaum sinnvoll).
  Dosierung 10–25 % (Weizenbrot 20–40 %) ist ein Erfahrungswert. Poolish/Biga: Hefe in % vom Mehl der Vorstufe;
  Weizensauerteig: Anstellgut, seine Menge zählt zur Gesamtversäuerung. Nur der Weizensauerteig geht in die Säureanzeige ein.
  Ältere Rezepte: der Poolish aus Schritt 5 wird beim Öffnen im Assistenten zur Vorstufe (Daten bleiben im Feld `Second`).
- Mehrstufige Sauerteige: Anteile beziehen sich auf das gesamte Sauerteigmehl, das Anstellgut kommt in die erste Stufe.
- Geschmack wird nur **angezeigt**, nicht eingestellt (ganzes Brot inkl. Hauptteigmehle):
  Säure = Σ Versäuerung × Getreidefaktor (Roggen 1, Dinkel 0,7, Weizen 0,6) × Mehltyp (Typ 405 = 0,8 … Vollkorn 1,2) × Reife,
  geteilt durch die Pufferwirkung aller Mehle (Mehltyp²) – Vollkorn bildet mehr Säure, schmeckt aber milder (ADB).
  Säurecharakter aus Temperatur (55 %), TA (25 %), Standzeit (20 %), Salz im Sauer macht milder. Mehlaroma aus Roggen-,
  Vollkorn- und Dunkelanteil. „Was wäre, wenn …“-Hinweise rechnen Änderungen nur durch. Schätzwerte.
- Reifezeit-Faustwert (nur 18–30 °C): Stunden bei 25 °C aus dem Anstellgut je Stufe, fester und salzig langsamer,
  je 10 °C wärmer etwa halbe Zeit.
- Schüttwasser: Mischrechnung Σ Masse × Wärmekapazität × Temperatur (Wasser 4,19, Mehl 1,6 kJ/kg·K) aller Teile,
  minus Knet-Erwärmung. Die Faustregel 2×/3× Teigtemperatur wird nur zum Vergleich angezeigt.

## Fachliche Grundlage (Stand 12/2026)

Richtwerte abgeglichen mit Quellen außerhalb der Hobbybäckerei: ADB Lochham (BROTpro 03/2024), GMF/Verband der Mühlen
„Lernfeld Vorteige“, IREKS Backakademie (brot+backwaren; Brandt & Gänzle 2006), Europa-Lehrmittel „Arbeitsheft Produktion“,
Leitsätze für Brot und Kleingebäck; ergänzend Richemont/Pistor (Detmolder Dreistufen), Brümmer (Detmold).

- Führungen: Detmolder Einstufen (TA 180–210, 25–30 °C, 15–24 h, Anstellgut 5/7/10 % mild/herzhaft/kräftig),
  Berliner Kurzsauer (TA 190, 35 °C, 3–4 h, 20 %, 50–70 % des Roggens versäuern), Monheimer Salzsauer (TA 200, 2 % Salz, 18–24 h),
  Dreistufen als Tagesführung (6/9/3 h) und Detmolder Dreistufen mit Grundsauer über Nacht (15–24 h).
- Versäuerter Anteil des Roggens: Roggenbrot ca. 40 %, Roggenmischbrot ca. 50 %, Weizenmischbrote mehr (bis 100 %).
- TA: Roggenbrot 175–180, Roggenmischbrot 172–176, Weizenmischbrot 166–170 (+ bis 10 bei Vollkorn/Schrot).
- Teigtemperatur: Roggenbrot 28–30, Roggenmischbrot 26–28, Weizenmischbrot 24–26, Weizen 22–24 °C.
- Brühstück 1 : 1 (55–60 °C, 3–6 h), Quellstück 1 : 1 kühl 14–18 h, Poolish ≥ 30 % des Mehls, 0,5–1 % Hefe.

## Phase 2a: Planung

- Assistent Schritte 7–9: Temperaturen (Schüttwasser), Ablauf, Backprofil – mit Richtwerten je Brotart.
- Rezeptansicht: Ablauf & Backen, Knopf „Backtag planen“. Ältere Rezepte: „Richtwerte übernehmen“.
- Backtag planen (/planen/…): rückwärts von „Brot aus dem Ofen um“; mehrstufige Sauerteige nacheinander,
  andere Vorstufen parallel; Ofen-Einschaltzeit; Kalenderdatei (.ics) mit Erinnerung je Schritt.

## Fertige Rezepte und Kastenformen

- Rezepte sind „in Entwicklung“ (frei bearbeitbar) oder „fertig“ (nur Menge). Umschalten in der Rezeptansicht;
  fertige Rezepte: „Kopie weiterentwickeln“ oder „Zurück in Entwicklung“.
- Kastenformen unter „Formen“: Innenmaße oder ausgelitertes Volumen. Menge = g Teig je Liter × Volumen.
  Richtwert je Brotart (Weizen 400 … Roggen 600 g/l); „passt genau – merken“ stellt den Wert pro Rezept ein.

## Daten

Alles liegt im Browser des jeweiligen Geräts. Unter **Sicherung** gibt es eine JSON-Datei
zum Aufbewahren und zum Übertragen PC → iPad.

## Auf das iPad (GitHub Pages)

1. Auf github.com ein neues Repository anlegen, z. B. `leckerbroot` (öffentlich – GitHub Pages ist für private
   Repositories nur in bezahlten Konten verfügbar).
2. „uploading an existing file“ → den **Inhalt** dieses Ordners hineinziehen (inkl. Ordner `.github`) → Commit.
3. Settings → Pages → Source: **GitHub Actions**.
4. Unter „Actions“ läuft „Auf GitHub Pages veröffentlichen“ (ca. 2–4 min). Danach ist die App erreichbar unter
   `https://<dein-name>.github.io/leckerbroot/`.
5. Auf dem iPad in Safari öffnen → Teilen → „Zum Home-Bildschirm“.

Bei jedem neuen Upload baut GitHub die App automatisch neu. Daten bleiben auf dem iPad erhalten.
Rezepte vom PC: dort unter „Sicherung“ exportieren, auf dem iPad importieren.
