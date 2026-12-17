# Planering och utfall

## Ursprunglig plan

Den ursprungliga kraven beskrev följande leveransordning.

1. **Uppdrag och konsultbokningar.** Registrera avtalsramar, priser och beställda timmar. Visa varning redan när en bokning överskrider sålda timmar.
2. **Veckorapport och budgetvy.** Registrera och godkänn tid, och visa återstående timmar och kronor direkt i uppdragsvyn.
3. **Månadsunderlag.** Förhandsvisa, fastställ och exportera godkänd tid. Verifiera särskilt månadsskiften, prisändringar och att två samtidiga försök att fastställa underlag inte kan debitera samma tidpost.

## Omplanering 7 december 2026

Datamodellen och migreringen fick första prioritet eftersom registrerade timmar måste bevaras innan de kan fördelas och summeras. Därefter kom kursramar, tidrapportering och månadsunderlag. Befintlig uppdragsvy, timvarning, lagring och API-struktur återanvändes för att hålla ändringen liten.

| Ursprunglig etapp | Utfall efter kravändringen |
| --- | --- |
| Uppdrag och konsultbokningar | Uppdragsramen och varningen finns kvar. Kurser har egna tim- och beloppsramar och en egen timvarning. Befintliga bokningsrader bevaras inom sina uppdrag. |
| Veckorapport och budgetvy | En konsult kan registrera tid per arbetsdatum på flera kurser samma vecka. Vyn visar registrerat mot avtalade timmar. Godkännande, veckomatris, timpriser och beräkning av förbrukade kronor ingår fortfarande i den bredare ursprungsplanen. |
| Månadsunderlag | Förhandsvisningen visar datumförda timmar för vald månad, med en summa per kurs och en för uppdraget. Fastställande, beloppsberäkning och export är kvar från den ursprungliga planen. Leveransen prioriterade kundens nya krav på kursfördelning och timsummor. |

Den faktiska kursfördelningen i kundens historik återstår tills kurskopplingarna är kända. Själva migreringen är automatisk och samma rad kan därefter flyttas till rätt kurs i vyn. Historiska bokningar kan avse beställd tid. Ett bekräftat arbetsdatum behövs innan raden tas med i månadsunderlaget. För gamla rader som omfattar flera kurser eller datum behövs kundens fördelningsunderlag och en separat uppdelning.

## Verifiering

- Alla 24 API-tester gick igenom. De omfattar bland annat rapportering på två kurser samma dag, kontroll av kurstillhörighet och omfördelning av en äldre rad med bibehållet ID och timantal.
- PostgreSQL-migrationen provades med tre äldre rader för två uppdrag. Antalet rader och summan på 17,50 timmar var desamma efter migrering, omkörning av migreringsskriptet och återmigrering.
- TypeScript-kontrollen och produktionsbygget för webbgränssnittet gick igenom.
