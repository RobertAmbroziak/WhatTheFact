# Wdrożenie WhatTheFact

Docelowy układ:

```text
przeglądarka ── https://wtf.ambrodev.pl ── Azure Static Web Apps (Free, frontend)
            └─ https://wtf-api.ambrodev.pl ── Cloudflare Tunnel ── Mikrus (Docker: API + PostgreSQL)
```

Front i API mają osobne adresy, ale są pod `ambrodev.pl`. Dzięki temu przeglądarka może wysyłać ciasteczko sesji gościa do API jako żądanie z poświadczeniami. API dopuszcza tylko skonfigurowany adres frontu.

## 1. Azure Static Web Apps

1. Zaloguj się do Azure jako `rob.ambroziak@outlook.pl` i utwórz **Static Web App**.
2. Wybierz plan **Free**, źródło wdrożenia **Other** i region taki jak dla pozostałych zasobów Azure. Front jest statyczny; API i baza nie będą uruchamiane w Azure.
3. W zasobie otwórz **Manage deployment token** i skopiuj token. Dodasz go do GitHuba jako sekret `AZURE_STATIC_WEB_APPS_API_TOKEN`.
4. W Static Web App → **Custom domains** dodaj `wtf.ambrodev.pl`. W Cloudflare utwórz wskazany przez Azure rekord CNAME `wtf` do wygenerowanej domeny `*.azurestaticapps.net` i ustaw go jako **DNS only**. Jeśli Azure zażąda osobnego rekordu TXT do weryfikacji, dodaj również ten rekord. Poczekaj na walidację domeny i certyfikat.

Plan Free obejmuje statyczny hosting, własne domeny i odnawiany automatycznie certyfikat TLS. Limity obejmują 100 GB transferu miesięcznie i dwa własne adresy na aplikację ([plany i limity Azure](https://learn.microsoft.com/en-us/azure/static-web-apps/plans), [limity](https://learn.microsoft.com/en-us/azure/static-web-apps/quotas)).

## 2. Cloudflare Tunnel i Mikrus

W Cloudflare utwórz osobny tunel, np. `whatthefact-api`. Dodaj publiczny hostname `wtf-api.ambrodev.pl`, usługa `HTTP`, adres `app:8080`. Tę nazwę rozwiązuje Cloudflare Tunnel z kontenera w tej samej sieci Docker; porty bazy i API nie są wystawiane publicznie na Mikrusie.

Po SSH na Mikrusie:

```sh
git clone https://github.com/RobertAmbroziak/WhatTheFact.git /opt/whatthefact
cd /opt/whatthefact/deploy/mikrus
cp .env.example .env
openssl rand -hex 32
nano .env
chmod 600 .env
docker compose config --quiet
docker compose up -d --build
docker compose ps -a
```

W `deploy/mikrus/.env` ustaw wygenerowane `POSTGRES_PASSWORD`, token Cloudflare `CLOUDFLARE_TUNNEL_TOKEN` oraz pozostaw `FRONTEND_ORIGIN=https://wtf.ambrodev.pl`. Compose uruchamia migracje PostgreSQL przy starcie API. Nie publikuj pliku `.env` ani tokenu w GitHubie.

Sprawdzenie API po uruchomieniu:

```sh
curl https://wtf-api.ambrodev.pl/api/health
```

Powinno zwrócić `{"status":"ok"}`. Migrowanie tworzy strukturę tabel, nie wypełnia puli pytaniami.

## 3. GitHub Actions

W repozytorium `RobertAmbroziak/WhatTheFact` otwórz **Settings → Secrets and variables → Actions**.

### Secrets

| Nazwa | Wartość |
|---|---|
| `AZURE_STATIC_WEB_APPS_API_TOKEN` | token Static Web App z kroku 1 |
| `VPS_SSH_PRIVATE_KEY` | klucz prywatny wdrożeniowy, którego klucz publiczny dodano do `authorized_keys` Mikrusa |
| `VPS_SSH_KNOWN_HOSTS` | zaufany klucz hosta Mikrusa, np. wynik `ssh-keyscan -p <port> <host>` zweryfikowany z panelem Mikrusa |

### Variables

| Nazwa | Wartość |
|---|---|
| `VITE_API_BASE_URL` | `https://wtf-api.ambrodev.pl` |
| `VPS_SSH_HOST` | host SSH Mikrusa |
| `VPS_SSH_PORT` | port SSH Mikrusa |
| `VPS_SSH_USER` | użytkownik SSH |
| `VPS_APP_PATH` | `/opt/whatthefact` |
| `DEPLOY_FRONTEND` | ustaw `true` po skonfigurowaniu Azure i sekretu tokenu |
| `DEPLOY_API` | ustaw `true` po pierwszym klonowaniu repo na Mikrusie i dodaniu sekretów SSH |

Zmienne `DEPLOY_FRONTEND` i `DEPLOY_API` są początkowo wyłączone. Włączenie ich uruchomi automatyczne wdrożenia zmian z `main`. Front wdraża się, gdy zmieni się `frontend/**`; API i Docker, gdy zmieni się `backend/**`, `deploy/mikrus/**` lub pliki obrazu. Oba workflowy można też uruchomić ręcznie z zakładki **Actions**.

## 4. Jednorazowe dane produkcyjne

PostgreSQL na Mikrusie jest osobną bazą i początkowo nie zawiera pytań. Po starcie trzeba zaimportować do niej CSV i obrazy z lokalnego katalogu źródłowego. Pliki z pytaniami pozostają poza repozytorium. Przed importem warto zrobić kopię zapasową, a po imporcie sprawdzić kategorie, tagi i liczbę pytań w `/api/catalog`, a także otworzyć przykładowe pytania graficzne w grze.

Nie używaj `docker compose down -v` — usuwa wolumen PostgreSQL i całą bazę.
