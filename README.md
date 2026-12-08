# WhatTheFact

Imprezowy quiz: jeden wspólny ekran **hosta** (TV, laptop, tablet) pokazuje pytania, a gracze odpowiadają na **telefonach** po zeskanowaniu kodu QR. *(English: [README.en.md](README.en.md))*

Stack: **.NET 10** (ASP.NET Core, SignalR, EF Core 10) · **React 19 + TypeScript** (Vite) · **SQL Server** (lokalnie) lub **PostgreSQL** (Docker).

## Jak działa gra

1. Na TV otwierasz aplikację i wybierasz **Host**. Pojawia się pokój z 5-znakowym kodem i kodem QR.
2. Gracze skanują QR (albo otwierają aplikację, wybierają **Gracz** i wpisują kod) i podają imię.
3. **Pierwszy gracz, który dołączy, zostaje adminem.** Pula pytań jest jedna. Na telefonie admin ustawia: liczbę pytań (domyślnie 10), kategorie i ewentualnie tagi w wybranej kategorii (domyślnie wszystkie), poziom od–do (domyślnie 1–5), czas na odpowiedź (domyślnie 25 s) i to, czy wyniki są widoczne na bieżąco (domyślnie nie). Panel pokazuje, ile pytań pasuje do ustawień. Każde pytanie ma zawsze 4 odpowiedzi (A–D).
4. Każde pytanie ma limit czasu. Poprawna odpowiedź to **1 pkt**, błędna lub spóźniona to 0. Gdy wszyscy odpowiedzą, odpowiedź odsłania się od razu.
5. Admin może odsłonić odpowiedź wcześniej, przejść dalej, zakończyć grę, **edytować punkty**, **przekazać admina** innemu graczowi oraz **blokować graczy** (i przywracać ich). Jeśli telefon admina zniknie na 30 s, admin przechodzi na następnego połączonego gracza.
6. **Język pokoju** ustawia tylko admin; TV i wszystkie telefony w pokoju (także dołączające później) przełączają się na niego. Poza pokojem język wynika z ustawień urządzenia.
7. **Ranking w trakcie gry jest domyślnie ukryty.** Każdy widzi tylko swoje punkty, admin też. TV po odsłonięciu pokazuje tylko liczbę głosów na każdą odpowiedź. Pełny ranking pojawia się dopiero w wynikach. Admin może w ustawieniach włączyć „Pokazuj wyniki na bieżąco”. Serwer nie wysyła cudzych punktów, więc nie da się ich podejrzeć w przeglądarce.
8. Każdy gracz po tapnięciu w swoje kółko z imieniem widzi **profil**: zmiana imienia, statystyki, historia gier i „Zapomnij mnie na tym urządzeniu”.

Blokada dotyczy tylko jednego pokoju i działa po koncie (ciasteczko) oraz po losowym ID urządzenia z `localStorage`, którego „zapomnij mnie” nie czyści. Celowo **nie** blokujemy po IP: gracze z jednego domu wychodzą do internetu przez ten sam adres. Tryb incognito lub inna przeglądarka omija blokadę – bez logowania nie da się tego uniknąć.

Zasady, które silnik już obsługuje:
- każda przeglądarka dostaje **konto gościa zapamiętane ciasteczkiem httpOnly** (365 dni);
- serwer zapisuje, **jakie pytania dany użytkownik już widział** (`UserQuestionHistory`). Spośród pasujących pytań najpierw idą te, których nie widział nikt w pokoju, a dopiero gdy się skończą, te widziane najrzadziej. Historia jest całego konta gracza (wszystkie gry, nie tylko dzisiejsze). Gracz, który dołączy po starcie gry, nie wchodzi do historii tej gry ani nie jest brany pod uwagę przy doborze pytań.

## Uruchomienie lokalne (SQL Server LocalDB)

Potrzebujesz .NET 10 SDK, Node 22+ i SQL Server LocalDB (albo dowolnego SQL Servera, wtedy zmień `ConnectionStrings:WhatTheFact`).

```bash
# 1) API – przy starcie migruje bazę (http://localhost:5180); pytań nie ma w kodzie, trzeba je zaimportować
cd backend
dotnet run --project src/WhatTheFact.Api

# 2) Frontend – Vite przekierowuje /api i /hubs do API (http://localhost:5173)
cd frontend
npm install
npm run dev
```

### Gra w sieci lokalnej (telefony)

Vite nasłuchuje na wszystkich interfejsach (`host: true`). **Ekran hosta otwórz pod adresem IP komputera**, np. `http://192.168.1.20:5173/host`, a nie pod `localhost`: kod QR używa adresu, pod którym otwarto hosta. Ekran hosta pokazuje ostrzeżenie, gdy jest otwarty przez `localhost`. Na Windowsie odblokuj port 5173 w zaporze.

## Baza danych: wybór providera

Provider ustawia się w konfiguracji, więc można go przełączyć zmienną środowiskową:

| Ustawienie | Zmienna środowiskowa | Wartości |
|---|---|---|
| `Database:Provider` | `Database__Provider` | `SqlServer` (domyślnie) / `PostgreSql` |
| `ConnectionStrings:WhatTheFact` | `ConnectionStrings__WhatTheFact` | connection string |
| `Database:MigrateOnStartup` | `Database__MigrateOnStartup` | `true` (domyślnie) / `false` |

Migracje każdego providera są w osobnych assembly (ten sam wzorzec co w AfterTab):
- SQL Server: `backend/src/WhatTheFact.Data/Migrations`
- PostgreSQL: `backend/src/WhatTheFact.Data.Migrations.PostgreSql/Migrations`

Po zmianie modelu **dodaj migrację dla obu providerów**:

```bash
cd backend
dotnet tool restore
dotnet ef migrations add <Nazwa> --project src/WhatTheFact.Data --startup-project src/WhatTheFact.Api --output-dir Migrations
dotnet ef migrations add <Nazwa> --project src/WhatTheFact.Data.Migrations.PostgreSql --startup-project src/WhatTheFact.Api --output-dir Migrations -- --Database:Provider=PostgreSql
```

Profil uruchomieniowy `http-postgres` startuje API na lokalnym PostgreSQL.

## Docker (PostgreSQL)

```bash
cp .env.example .env
# Ustaw w .env długie, losowe POSTGRES_PASSWORD
docker compose up -d --build
# → http://<ip-serwera>:8080
```

Jeden obraz: build Reacta jest serwowany przez API z `wwwroot`. Compose wymaga `POSTGRES_PASSWORD` z pliku `.env`; opcjonalnie ustaw tam też `APP_PORT`. Za reverse proxy z HTTPS nagłówki `X-Forwarded-*` są respektowane, więc ciasteczko sesji dostaje `Secure`. Proxy musi przepuszczać WebSockety dla `/hubs/game`.

## Testy

```bash
cd backend
dotnet test --project tests/WhatTheFact.Tests
```

Testy jednostkowe obejmują silnik gry (`GameRoom`: punktacja, timer, admin, widzowie, ponowne łączenie, blokady, język pokoju, ranking) i dobór pytań (historia, przycinanie odpowiedzi).

## Struktura

```
backend/
  src/WhatTheFact.Api/            kontrolery, GameHub (SignalR), silnik gry (Game/), sesje w ciasteczku (Auth/)
  src/WhatTheFact.Data/           encje, AppDbContext, wybór providera, migracje SQL Server
  src/WhatTheFact.Data.Migrations.PostgreSql/
  tests/WhatTheFact.Tests/
frontend/
  src/pages/                      HomePage (przełącznik Host/Gracz), HostPage (TV), JoinPage + PlayerGame (telefon), Admin
  src/game/                       połączenie SignalR, odliczanie, kontekst użytkownika
  src/i18n/                       pl.json, en.json
```

Stan gry jest w pamięci API (`RoomRegistry`), więc restart API kończy trwające pokoje. Użytkownicy, pytania i historia pytań są w bazie.

## Baza pytań

W kodzie nie ma żadnych pytań, kategorii ani grafik (brak seeda). Wszystko trafia do bazy importem.

- **`Categories`** – słownik kategorii (ok. 10). Nazwa i opis w `CategoryTranslations` (pl, en; brakujący język → polski).
- **`Tags`** – podkategorie. Każdy tag należy do jednej kategorii (`CategoryId`), nazwa jest unikalna w obrębie kategorii.
- **`Questions`** – jedna wspólna pula: `Text`, `CorrectAnswer`, `WrongAnswer1..3` (zawsze 3 błędne), `CategoryId`, `TagId`, `Level` 1–5, `Type`. Klucz obcy `(CategoryId, TagId) → Tags(CategoryId, Id)` sprawia, że baza sama odrzuci tag z innej kategorii. `Level` i `Type` pilnują constrainty.
- **Typy pytań** (`QuestionType`): `Text` (0) – tekst i 4 odpowiedzi tekstowe; `ImageAnswers` (1) – tekst i 4 obrazy w odpowiedziach (`CorrectAnswerImageId`, `WrongAnswerNImageId`; tekst odpowiedzi to opcjonalny podpis, widoczny dopiero po odsłonięciu); `ImageQuestion` (2) – tekst z obrazem (`ImageId`) i 4 odpowiedzi tekstowe.

Grafiki są w tabeli `MediaAssets` (bajty w `varbinary(max)` / `bytea`, typ MIME, SHA-256, a także źródło, licencja i autor). Identyczne zdjęcie jest zapisane raz. Docelowo ok. 800×800 px, JPEG ok. 200 kB. API serwuje je pod `GET /api/media/{id}` z `Cache-Control: immutable` i `ETag`. Na ekranie zdjęcie zawsze stoi w kwadratowej ramce, a w rogu ma podpis „autor · licencja” (wymagany np. przez CC BY-SA).

`GET /api/catalog` zwraca kategorie z tagami i liczbą pytań na każdym poziomie; panel admina liczy z tego pulę pasujących pytań.

## Historia gier i statystyki

Gdy gra dochodzi do wyników (ostatnie pytanie albo „Koniec”), serwer zapisuje ją w `PlayedGames` i wyniki graczy w `PlayedGamePlayers`. Gdy admin poprawi punkty na ekranie wyników, zapis jest aktualizowany. `GET /api/me/stats` zwraca: liczbę gier, wygranych, sumę punktów i **średnie miejsce w %**: przy N graczach miejsce daje N − miejsce punktów rankingowych (4 graczy: 3, 2, 1, 0), a procent to zdobyte ÷ możliwe. Ex aequo dzieli miejsce. Gra solo nie liczy się jako wygrana ani do procentu.

## Kolejne kroki (poza pierwszą wersją)

- konta trwałe: e-mail i hasło, Google, Facebook (model `User.IsGuest` jest gotowy);
- import pytań z plików CSV i edytor pytań;
- upload grafik do pytań i odpowiedzi (tabela `MediaAssets`, `MediaStore.GetOrAddAsync` i wyświetlanie w UI już są).
