# Komplettering

Registrera uppdrag och lägg till kurser med varsin ram i timmar och kronor exklusive moms. Varje ny tidrapport har konsult, kurs, arbetsdatum och timmar. Samma konsult kan rapportera på flera kurser samma dag eller vecka. Vyn visar registrerade timmar och varnar när uppdragets eller en kurs timram överskrids.

Välj månad under **Fakturaunderlag** för att se rapporterade timmar per kurs och summan för det valda uppdraget. Arbetsdatumet avgör vilken månad timmarna tillhör, även när en arbetsvecka går över ett månadsskifte.

## Kör med Docker Compose

```sh
docker compose up --build
```

På äldre Docker-installationer med Compose som separat kommando används `docker-compose up --build`.

Öppna [uppdragsöversikten](http://localhost:8180). API:t nås via samma adress under `/api/assignments`. API:t kör väntande EF Core-migrationer när databasen är redo och PostgreSQL sparar data i en namngiven Docker-volym. Compose använder lokala utvecklingsuppgifter och hemsidan saknar inloggning.

Lokalt använder webben port 8180 och PostgreSQL port 5433. portarna kan ändras med `WEB_PORT` och `POSTGRES_PORT` i `.env` Anpassa även `ConnectionStrings__Postgres` om backend körs utanför Compose mot en annan databasport.

## Utveckla lokalt

Starta PostgreSQL i Compose och kör sedan backend och frontend i varsin terminal. Det kräver .NET 11 och Node.js 22.12 eller senare.

```sh
docker compose up -d db
dotnet run --project backend/missionControl --launch-profile http
```

```sh
cd frontend
npm ci
npm run dev
```

Öppna [Vites utvecklingsserver](http://localhost:5173). Den vidarebefordrar API-anrop till backend på port 5156.

## Kör backendtesterna

```sh
dotnet test Komplettering.slnx
```

Integrationstesterna kör API:t för uppdrag, kurser och tidrapporter med en tillfällig SQLite-databas i minnet. De kan köras utan Docker eller PostgreSQL.

## Datamodell

```mermaid
erDiagram
    Assignments ||--o{ Courses : har
    Courses ||--o{ ConsultantBookings : har

    Assignments {
        uuid Id PK
        varchar Name "Uppdragsnamn, högst 150 tecken"
        varchar Customer "Kundnamn, högst 150 tecken"
        numeric SoldHours "10 siffror, varav 2 decimaler"
        numeric ContractAmountSek "12 siffror, varav 2 decimaler"
    }

    Courses {
        uuid Id PK
        uuid AssignmentId FK
        varchar Name
        numeric SoldHours
        numeric ContractAmountSek
        boolean IsUnallocated "Äldre rader som väntar på kursfördelning"
    }

    ConsultantBookings {
        uuid Id PK
        uuid CourseId FK
        varchar ConsultantName "Konsultnamn, högst 150 tecken"
        numeric OrderedHours "Registrerade timmar med två decimaler"
        date WorkDate "Kan saknas på äldre rader"
    }
```

Uppdragets avtalsram finns kvar. Varje kurs har en egen avtalsram, och varje tidrad tillhör en kurs. Databastabellen `ConsultantBookings` och API-sökvägen `/bookings` används även för kursbaserade tidrapporter. För nya rader krävs `courseId` och `workDate`.

## Fördela äldre timmar

Migrationen kopplar befintliga rader till **Ej kursfördelat** inom respektive uppdrag och bevarar radens ID, konsult och timmar. Historiken innehåller uppdrag, konsult och beställda timmar. Kurs och arbetsdatum behöver hämtas från kundens underlag.

1. Lägg upp de avtalade kurserna i uppdraget.
2. Välj **Ändra** på en äldre rad och välj kurs. När du sparar uppdateras samma rad och uppdragets totalsumma blir densamma så länge timantalet är oförändrat.
3. Ange arbetsdatum när du har bekräftat att timmarna utfördes den dagen. Timmar som ännu saknar datum syns i uppdragsvyn och ligger utanför månadsunderlaget.

Om en gammal rad avser flera kurser eller arbetsdagar krävs en verifierad uppdelning från kunden. Gränssnittet flyttar hela rader. Återmigrering återställer kopplingarna till uppdrag och tar bort kursramar och arbetsdatum.

## Kodstruktur

- `backend/missionControl/Features/Assignments` innehåller uppdrag, kurser, tidrapporter, API och beräkningen av överskridna timramar.
- `backend/missionControl/Data` innehåller EF Core-konfiguration och migrationer.
- `frontend/src/features/assignments` innehåller uppdragsvyn, formulären och API-klienten.

För att prova kursflödet, skapa ett uppdrag och två kurser. Rapportera 8 respektive 6 timmar på de två kurserna för samma konsult och datum. Välj datumets månad i fakturaunderlaget. Kurserna ska visa 8 och 6 timmar och uppdraget 14 timmar. Sänk den första kursens timram till 7 timmar för att prova kursvarningen.

Se [planering och utfall](PLANERING.md) för jämförelsen med den ursprungliga planen.
