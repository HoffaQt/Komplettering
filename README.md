# Komplettering

Registrera uppdrag med sålda timmar och avtalat belopp i kronor exklusive moms. Lägg till konsultbokningar med namn och beställda timmar. Uppdragsvyn visar bokningarnas sammanlagda timmar och hur mycket avtalsramen överskrids. Bokningen går att spara även när varningen visas.

## Kör med Docker Compose

```sh
docker compose up --build
```

På äldre Docker-installationer med Compose som separat kommando används `docker-compose up --build`.

Öppna [uppdragsöversikten](http://localhost:8180). API:t nås via samma adress under `/api/assignments`. API:t kör den första EF Core-migrationen när databasen är redo och PostgreSQL sparar data i en namngiven Docker-volym. Compose använder lokala utvecklingsuppgifter och hemsidan saknar inloggning.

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

Integrationstesterna kör uppdrags- och boknings-API:t med en tillfällig SQLite-databas i minnet. De kan köras utan Docker eller PostgreSQL.

## Datamodell

```mermaid
erDiagram
    Assignments ||--o{ ConsultantBookings : har

    Assignments {
        uuid Id PK
        varchar Name "Uppdragsnamn, högst 150 tecken"
        varchar Customer "Kundnamn, högst 150 tecken"
        numeric SoldHours "10 siffror, varav 2 decimaler"
        numeric ContractAmountSek "12 siffror, varav 2 decimaler"
    }

    ConsultantBookings {
        uuid Id PK
        uuid AssignmentId FK
        varchar ConsultantName "Konsultnamn, högst 150 tecken"
        numeric OrderedHours "10 siffror, varav 2 decimaler"
    }
```

Varje konsultbokning tillhör ett uppdrag. Ett uppdrag kan ha noll eller flera bokningar. Om ett uppdrag tas bort i databasen tas även dess bokningar bort.

Alla kolumner är obligatoriska. Sålda och beställda timmar måste vara större än noll. Avtalsbeloppet anges i kronor exklusive moms och får vara noll eller högre.

API:t räknar fram uppdragets `orderedHours` genom att summera bokningarnas timmar. `exceededHours` är antalet timmar utöver de sålda timmarna, och `isOverbooked` är sant när det värdet är större än noll.

## Kodstruktur

- `backend/missionControl/Features/Assignments` innehåller uppdrag, konsultbokningar, API och beräkningen av överbokade timmar.
- `backend/missionControl/Data` innehåller EF Core-konfiguration och migrationer.
- `frontend/src/features/assignments` innehåller uppdragsvyn, formulären och API-klienten.

För att prova varningsgränsen, skapa ett uppdrag på 100 timmar och lägg till två bokningar på 60 respektive 40 timmar. Ändra sedan den andra bokningen till 45 timmar. Varningen ska visa ett överskridande på 5 timmar. Den försvinner om du höjer de sålda timmarna till 105.
