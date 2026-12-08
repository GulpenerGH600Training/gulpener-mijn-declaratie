# Gulpener Mijn Declaratie

Interne webapp voor het indienen, beoordelen en exporteren van declaraties.

## Merkvarianten

De merkvariant wordt bepaald door het eerste padsegment: `/centraal-beheer`, `/avero` of `/interpolis`. Alle applicatiepagina's, aanmeld- en herstel-links behouden dit segment. De root, oude ongeprefixte applicatielinks en onbekende merkpaden geven een 404. Statische bestanden blijven ook zonder merkpad beschikbaar.

De varianten delen gebruikers, sessies, rechten en declaraties. Een merkpad is geen scheiding tussen organisaties of gegevens.

## Functionaliteit

- Medewerkersaccounts worden door een beheerder aangemaakt; er is geen openbare registratie.
- Identity verzorgt wachtwoordhashing, lockout na vijf mislukte pogingen en sessiebeveiliging.
- Rollen zijn `Employee`, `Manager` en `Administrator`. Managers zien alleen declaraties van medewerkers die door een beheerder aan hen zijn gekoppeld.
- Een declaratie bevat datum, bedrag in EUR, vrije categorie, omschrijving en een bonnetje (PDF, JPEG of PNG tot 10 MB).
- Bonnetjes staan buiten de publieke webmap en zijn alleen te downloaden door de indiener, de gekoppelde manager of een beheerder.
- Alleen de gekoppelde manager kan goedkeuren of afwijzen. Een reden is verplicht bij afwijzen; de status is zichtbaar voor de indiener.
- Beheerders kunnen goedgekeurde declaraties als generieke CSV exporteren. De export bevat bedragen als decimale getallen in EUR; er is nog geen koppeling met een boekhoudpakket.

## Vereisten

- .NET 10 SDK
- NuGet-toegang tot de publieke packages voor ASP.NET Core Identity en Entity Framework Core SQLite

## Eerste beheerder

Stel bij de eerste start de volgende omgevingsvariabelen in. De combinatie van beide waarden maakt het eerste beheeraccount aan. Kies een uniek sterk wachtwoord en lever dit nooit op in broncode of configuratiebestanden.

```powershell
$env:BootstrapAdmin__Email = "beheerder@example.com"
$env:BootstrapAdmin__Password = "<sterk-uniek-wachtwoord>"
dotnet run
```

De rollen en SQLite-databasemigraties worden bij het opstarten aangemaakt. Zonder deze variabelen start de app wel, maar kan alleen een reeds bestaande gebruiker inloggen. Er is bewust geen standaardwachtwoord.

Een beheerder maakt medewerker- en manageraccounts aan via **Gebruikersbeheer**. Het initiële wachtwoord moet buiten de app om veilig worden gedeeld. Voor wachtwoordherstel maakt de beheerder een eenmalige herstel-link en deelt die veilig met de medewerker. De app verstuurt geen e-mail.

## Bouwen en testen

```powershell
dotnet restore
dotnet build
dotnet test
```

Lokaal gebruikt de app SQLite (`app.db`). Uploads worden opgeslagen onder `App_Data/receipts`; beveilig deze map en de database bij deployment als persoonsgegevens. Gebruik voor productie HTTPS en een beheerde database-/back-upstrategie.
