# AgredoApplication.Maui.Onboarding

[English](README.md) · **Deutsch**

Ein Onboarding für .NET MAUI, das man beschreibt statt zeichnet. Schritte können von früheren Antworten abhängen, der Stand bleibt beim Schließen der App erhalten, und ein Update zeigt nur, was neu ist.

## Einrichten

Setzt .NET 11 voraus. Läuft auf Android 24+, iOS 15+, Mac Catalyst 15+, Windows 10.0.19041+ und reinem `net11.0`, zum Beispiel in Avalonia-Apps unter Linux. Apps mit einer neueren Windows-Version können das Paket ebenfalls nutzen.

```
dotnet add package AgredoApplication.Maui.Onboarding
```

Eigene Projekte für ViewModels und Services brauchen nur `AgredoApplication.Onboarding`, das kein MAUI kennt.

1. `builder.UseAgredoOnboarding(options => { … })` in `MauiProgram` aufrufen.
2. Einen `OnboardingFlow` mit seinen Schritten beschreiben. Ein vollständiges Beispiel steht in der [englischen README](README.md#setup).
3. Über `IOnboardingPresenter` anzeigen: `await onboarding.ShowIfDueAsync(flow)`. Das Ergebnis enthält alle Antworten.

`ShowAsync(flow, isRepeated: true)` zeigt den Ablauf noch einmal, mit den alten Antworten.

## Schritte

| Schritt | Zeigt |
|---|---|
| `InfoStep` | Bild, Titel, Text |
| `ChoiceStep` | eine oder mehrere Möglichkeiten, auch abhängig von früheren Antworten |
| `NumberStep` | eine Zahl mit Minus und Plus |
| `TextStep` | ein kurzes Textfeld |
| `ActionStep` | erklärt etwas und führt es dann aus, zum Beispiel eine Berechtigung |
| `CustomStep` | eine eigene Ansicht |

Jeder Schritt kennt `ShowWhen`, `IsOptional`, `NextText` und `Since`. Für mehr leitet man von `OnboardingStep` ab.

## Anpassen

- **Aussehen:** `OnboardingTheme` mit Farben, Schriften, Größen, Übergang und Fortschrittsanzeige, `DarkTheme` für den dunklen Modus
- **Texte der Knöpfe:** `options.Labels`, Deutsch und Englisch sind eingebaut
- **Texte aus Ressourcen:** `new StepText(() => Strings.Welcome)`
- **Bilder und Animationen:** `options.CreateVisual` macht aus dem Namen in `Visual` eine beliebige Ansicht
- **Eigene Ansicht für eine Schrittart oder einen einzelnen Schritt:** `options.UseView`, die Einzelteile liefert `StepViews`
- **Auf einer eigenen Seite:** `OnboardingView` einsetzen und `Session` setzen
- **Anderer Speicher:** eigenen `IOnboardingStore` vor `UseAgredoOnboarding` registrieren

## Neues zeigen

`Version` des Ablaufs erhöhen und bei neuen Schritten `Since` auf diese Zahl setzen. Neue Nutzer sehen alles, bestehende nur die neuen Schritte. Wer die App schon vor dem Onboarding hatte, wird mit `IOnboardingService.MarkAsSeenAsync` vermerkt.

## Veröffentlichen

Jeder gemergte Pull Request veröffentlicht beide Pakete auf nuget.org und legt ein GitHub-Release an. Normal folgt auf 0.1.0 die 0.1.1. Die Labels `minor` und `major` erhöhen stattdessen diese Stelle, `no-release` veröffentlicht nichts, reine Änderungen an der Doku ebenfalls nicht. Der Workflow lässt sich auch von Hand starten.

## Lizenz

[MIT](LICENSE)
