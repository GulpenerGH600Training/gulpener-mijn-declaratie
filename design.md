# Design System: Declaraties · Centraal Beheer
**Project ID:** Niet van toepassing — bestaande ASP.NET MVC-app, geen Stitch-project

## 1. Visual Theme & Atmosphere

Een energieke, open en betrouwbare interface. CB Green brengt frisse energie; Deep Green zorgt voor rust, vertrouwen en leesbaar contrast. Gebruik CB Green als dominante merkdrager en Deep Green als tegengewicht. Witruimte en heldere uitlijning houden formulieren en declaratiegegevens zakelijk en makkelijk scanbaar.

De Centraal Beheer [merkgids voor kleuren](https://communicatieshop.centraalbeheer.nl/modules/product/DigitalStyleGuide/default/index.aspx?ItemId=7240) is leidend voor kleurgebruik. De app behoudt haar bestaande declaratie-inhoud en gebruikt geen huisstijlelementen die niet door de bekeken richtlijn zijn bevestigd.

## 2. Color Palette & Roles

### Primair

- **CB Green (#00E069):** dominante merk- en introductiekleur; gebruik op de homepage en voor positieve statussen. Gebruik Deep Green voor tekst op deze heldere achtergrond.
- **Deep Green (#003615):** merklogo, koppen, utilitybalk, footer, donkere vlakken en hoofdtekst. Dit is de belangrijkste contrastkleur.

### Functioneel

- **Trust Blue (#0056E8):** primaire actieknoppen en hyperlinks. Gebruik witte tekst op de blauwe knop.
- **Alarming Red (#FF5E60):** uitsluitend voor blokkerende signalen, zoals een foutmarkering of rode rand. Niet gebruiken als algemene accentkleur of voor lopende tekst.

### Secundair

Gebruik secundaire kleuren alleen wanneer het primaire palet al duidelijk aanwezig is, en doseer ze terughoudend.

- **Smart Lime (#D2F475):** wachtende of aandacht vragende status, met Deep Green tekst.
- **Soft Peach (#FF8F68):** afgewezen status, met Deep Green tekst.
- **Calm Lilac (#C397FD):** optionele illustratieve of datavisualisatie-accentkleur.
- **Clear Sky (#78B3F9):** optionele illustratieve of datavisualisatie-accentkleur.

### Digitale tints en neutrale vlakken

De merkgids staat tints in stappen van 20 toe voor digitale interfaces. De onderstaande tinten zijn in de app afgeleid van de primaire merkkleuren:

- **CB Green 20%-tint (#CCF9E1):** lichte positieve vlakken en tabelkoppen.
- **Deep Green 80%-tint (#335E44):** secundaire tekst met behoud van leesbaar contrast.
- **Deep Green 20%-tint (#CCD7D0):** randen en scheidingslijnen.
- **Wit (#FFFFFF):** formulieren, declaratieoverzicht en rustige contentvlakken.

### Contrast

Hanteer minimaal 4,5:1 voor gewone tekst en 3:1 voor grote tekst. De huidige basiskoppelingen zijn gecontroleerd: Deep Green op CB Green is 7,71:1, wit op Trust Blue is 6,01:1, Deep Green op Smart Lime is 11,01:1 en Deep Green op Soft Peach is 6,10:1. Gebruik alleen combinaties die aan de merkgids en WCAG voldoen.

## 3. Typography Rules

De huidige app gebruikt een systeem-sans-serif: Segoe UI met Arial als fallback. Koppen zijn stevig en compact, met een nauwe regelafstand; lopende tekst blijft rustig en links uitgelijnd. Gebruik sentence case en maak hiërarchie met grootte en gewicht, niet met decoratieve labels.

De bekeken merkgidspagina beschrijft kleuren, niet een officieel lettertype. Behandel de lokale systeemlettertypes daarom als implementatiekeuze, niet als bevestigde Centraal Beheer-typografie.

## 4. Component Stylings

- **Buttons:** Trust Blue met witte tekst voor primaire acties; Deep Green voor hover. Secundaire knoppen gebruiken Deep Green. Een blokkerende actie krijgt een Alarming Red-rand, met Deep Green tekst voor voldoende contrast.
- **Links:** Trust Blue; Deep Green bij hover en focus.
- **Cards/Containers:** overwegend vlak en hoekig. Het declaratievoorbeeld staat op een Deep Green vlak met een witte, rechthoekige bonkaart en een CB Green bovenrand. Gebruik schaduw alleen als subtiele offset bij dat voorbeeld.
- **Inputs/Forms:** witte achtergrond, Deep Green tekst en Deep Green 20%-tint als rand. Trust Blue markeert focus. Validatiefouten gebruiken Deep Green tekst met een klein Alarming Red-signaal.
- **Statussen:** CB Green voor goedgekeurd, Smart Lime voor wachtend en Soft Peach voor afgewezen; alle statustekst is Deep Green.
- **Meldingen:** lichte CB Green-tint voor succes, Smart Lime voor aandacht en een rode rand voor blokkerende fouten.

## 5. Layout Principles

- Een smalle Deep Green utiliteitsstrook boven een witte hoofdnav; merk links, navigatie en accountacties ernaast.
- De homepage gebruikt een brede CB Green introductie met links de boodschap en actie en rechts een Deep Green declaratievoorbeeld.
- Interne pagina’s staan op een witte basis met een begrensde inhoudsbreedte. Formulieren blijven compact; tabellen blijven horizontaal scrollbaar op smalle schermen.
- Lijn content links uit. Gebruik twee kolommen op brede schermen en stapel de introductie op mobiel.
- Houd focus zichtbaar, respecteer `prefers-reduced-motion` en controleer contrast bij elke nieuwe kleurcombinatie.
