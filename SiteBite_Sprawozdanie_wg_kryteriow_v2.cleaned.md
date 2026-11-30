# SiteBite – sprawozdanie według kryteriów projektu

Materiał przeznaczony do wykorzystania przy tworzeniu sprawozdania. Układ odpowiada kryteriom oceny projektu: aplikacja CRUD i CI/CD, bezpieczeństwo, wdrożenie kontenerowe/VM, komunikacja mikroserwisów oraz testy w pipeline. Fragmenty kodu należy przed wklejeniem do finalnego dokumentu porównać z aktualną wersją repozytorium.

---

## 1. Aplikacja CRUD i proces CI/CD

**Kryterium:** Aplikacja CRUD wdrożona z wykorzystaniem procesu CI/CD.

### Opis

SiteBite jest aplikacją internetową umożliwiającą tworzenie i zarządzanie krótkimi adresami URL. Użytkownik może utworzyć link na podstawie adresu docelowego, wyświetlić listę utworzonych linków, pobrać informacje o wybranym linku oraz usuwać linki. Operacje są udostępniane przez REST API i realizowane przez Main API.

Backend został napisany w C# z wykorzystaniem ASP.NET Core. Logika operacji na linkach znajduje się w warstwie serwisów, natomiast kontrolery odpowiadają za obsługę żądań HTTP i zwracanie odpowiedzi. Dane są przechowywane w PostgreSQL, a komunikację z bazą realizuje Entity Framework Core.

Projekt korzysta z GitHub Actions do automatyzacji sprawdzania i budowania aplikacji. Po zmianach w repozytorium uruchamiane są zadania CI, obejmujące testy backendu, frontendowe sprawdzenia oraz testy E2E. Po pomyślnym przejściu wymaganych etapów pipeline może publikować obrazy kontenerów, które są następnie wykorzystywane w środowisku wdrożeniowym.

### Przykład kodu – endpoint tworzenia linku

**Plik:** `src/SiteBite.Api/Controllers/LinksController.cs`

```csharp
[HttpPost]
[EnableRateLimiting("create-link")]
public async Task<ActionResult<LinkResponse>> Create(
    CreateLinkRequest request,
    CancellationToken cancellationToken)
{
    var link = await linkService.CreateAsync(
        request.OriginalUrl,
        GetSessionKey(),
        cancellationToken);

    var response = MapToResponse(link);

    return CreatedAtAction(
        nameof(GetById),
        new { id = link.Id },
        response);
}
```

**Opis fragmentu:** Endpoint przyjmuje dane dotyczące adresu docelowego, przekazuje je do serwisu biznesowego i zwraca odpowiedź `201 Created` z informacją o utworzonym zasobie. Logika tworzenia linku nie jest wykonywana bezpośrednio w kontrolerze, co ułatwia testowanie i utrzymanie aplikacji.

### Przykład kodu – zapis danych

**Plik:** `src/SiteBite.Infrastructure/Services/LinkService.cs`

```csharp
var link = new ShortLink
{
    Id = Guid.NewGuid(),
    OriginalUrl = uri.ToString(),
    ShortCode = shortCode,
    CreatedAt = DateTime.UtcNow,
    IsActive = true,
    SessionKey = sessionKey
};

context.ShortLinks.Add(link);
await context.SaveChangesAsync(cancellationToken);
```

**Opis fragmentu:** Po wygenerowaniu krótkiego kodu serwis tworzy obiekt reprezentujący link i zapisuje go w bazie PostgreSQL przy użyciu EF Core.


---

## 2. Bezpieczeństwo transmisji i przechowywania danych

**Kryterium:** Uwzględnienie bezpieczeństwa podczas przesyłania i przechowywania danych, m.in. HTTPS i zabezpieczenie sekretów.

### Opis

Ruch zewnętrzny do aplikacji jest obsługiwany przez Nginx, który pełni rolę reverse proxy i obsługuje konfigurację HTTPS. Backend API nie jest bezpośrednio wystawiony na publiczny port aplikacyjny – w konfiguracji wdrożenia ruch jest przekazywany do kontenerów przez reverse proxy.

W pipeline CI/CD dane wymagane do wdrożenia, takie jak dane uwierzytelniające lub klucz SSH, są przechowywane w GitHub Secrets, a nie wpisywane bezpośrednio do kodu workflow. Dzięki temu poufne wartości nie są częścią repozytorium.

Aplikacja wykorzystuje również walidację danych wejściowych, kontrolowane odpowiedzi błędów, nagłówki bezpieczeństwa oraz mechanizm rate limiting ograniczający liczbę żądań tworzenia linków. Baza PostgreSQL przechowuje dane aplikacji na wolumenie, co zapewnia ich trwałość pomiędzy odtworzeniami kontenerów.

> **Uwaga do sprawozdania:** nie należy twierdzić, że wszystkie dane w bazie są szyfrowane na poziomie aplikacji, jeśli repozytorium nie implementuje takiego mechanizmu. W projekcie potwierdzono HTTPS dla transmisji zewnętrznej, ochronę sekretów w CI/CD, ograniczenia dostępu do usług i trwałe przechowywanie danych.

### Przykład kodu – nagłówki bezpieczeństwa

**Plik:** `src/SiteBite.Api/Middleware/SecurityHeadersMiddleware.cs`

```csharp
var headers = context.Response.Headers;

headers["X-Content-Type-Options"] = "nosniff";
headers["X-Frame-Options"] = "DENY";
headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
headers["Content-Security-Policy"] =
    "default-src 'self'; frame-ancestors 'none';";

headers.Remove("X-Powered-By");
headers.Remove("Server");
```

**Opis fragmentu:** Middleware dodaje do odpowiedzi HTTP nagłówki ograniczające wybrane zachowania przeglądarki, m.in. osadzanie strony w ramkach i interpretację typów MIME. Usuwane są również wybrane nagłówki ujawniające informacje o technologii serwera.

### Przykład kodu – ograniczenie liczby żądań

**Plik:** `src/SiteBite.Api/Program.cs`

```csharp
options.AddPolicy("create-link", httpContext =>
{
    var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown";

    return RateLimitPartition.GetFixedWindowLimiter(
        ipAddress,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true
        });
});

options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
```

**Opis fragmentu:** Limit jest przypisywany do adresu IP klienta i działa w określonym oknie czasowym. Po przekroczeniu limitu API zwraca status HTTP `429 Too Many Requests`.


---

## 3. Wdrożenie – maszyna wirtualna i kontenery Docker

**Kryterium:** Wdrożenie na maszynie wirtualnej lub z wykorzystaniem kontenerów Docker, np. Docker Compose.

### Opis

Aplikacja została wdrożona na maszynie wirtualnej Azure z systemem Ubuntu. Poszczególne komponenty uruchamiane są jako kontenery Docker zarządzane przez Docker Compose. W środowisku produkcyjnym działają Main API, Analytics API oraz baza PostgreSQL.

Obrazy API są publikowane w GitHub Container Registry. Podczas aktualizacji środowiska maszyna wirtualna pobiera nowe obrazy i uruchamia kontenery zgodnie z konfiguracją Compose. Dane bazy przechowywane są w wolumenach Docker, dzięki czemu nie są usuwane podczas wymiany kontenerów.

Nginx pełni funkcję reverse proxy, kierując ruch z domeny do aplikacji. Dla domeny skonfigurowano dostęp HTTPS.

W projekcie nie wykorzystano Terraform ani Ansible do automatycznego provisioningu VM. Maszyna wirtualna została skonfigurowana bezpośrednio w Azure, natomiast uruchamianie i aktualizacja aplikacji są realizowane przy użyciu Docker Compose i pipeline wdrożeniowego.

### Przykład kodu – konfiguracja usług Docker Compose

**Plik:** `compose.prod.yaml`

```yaml
services:
  sitebite-api:
    image: ghcr.io/bardirty/sitebite-api:${IMAGE_TAG}
    ports:
      - "127.0.0.1:8080:8080"
    depends_on:
      sitebite-db:
        condition: service_healthy

  sitebite-analytics-api:
    image: ghcr.io/bardirty/sitebite-analytics-api:${IMAGE_TAG}
    depends_on:
      sitebite-analytics-db:
        condition: service_healthy

  sitebite-db:
    image: postgres:18
    volumes:
      - sitebite-postgres-data:/var/lib/postgresql/data

volumes:
  sitebite-postgres-data:
```

**Opis fragmentu:** Compose definiuje komponenty aplikacji, ich obrazy, zależności oraz trwały wolumen bazy danych. Main API jest publikowane na lokalnym interfejsie hosta, dzięki czemu publiczny ruch może być przekazywany przez Nginx.


---

## 4. Architektura mikrousług – co najmniej dwa komunikujące się komponenty

**Kryterium:** Architektura mikroserwisowa, w której co najmniej dwa serwisy/kontenery komunikują się ze sobą.

### Opis

SiteBite wykorzystuje podział na Main API oraz Analytics API. Main API odpowiada za główną funkcjonalność aplikacji: tworzenie, przechowywanie, wyszukiwanie i przekierowywanie krótkich linków. Analytics API realizuje odrębną odpowiedzialność – rejestrowanie zdarzeń kliknięć i udostępnianie statystyk.

Komunikacja między usługami odbywa się przez HTTP i format JSON. Main API wysyła do Analytics API informacje o kliknięciach, a następnie może pobierać zagregowane dane statystyczne. Usługi posiadają oddzielne bazy danych, co ogranicza bezpośrednie sprzężenie komponentów.

Ważnym elementem projektu jest odporność przekierowania na niedostępność Analytics API. Jeżeli wysłanie zdarzenia analitycznego zakończy się wyjątkiem, Main API nadal zwraca przekierowanie do oryginalnego adresu. W obecnej implementacji komunikacja analityczna jest synchroniczna, a błędy są ignorowane; oznacza to, że system nie gwarantuje zapisania każdego kliknięcia.

### Przykład kodu – wysyłanie zdarzenia do Analytics API

**Plik:** `src/SiteBite.Infrastructure/Services/AnalyticsService.cs`

```csharp
var request = new
{
    LinkId = linkId,
    OccurredAtUtc = occurredAtUtc,
    ReferrerDomain = referrerDomain
};

await httpClient.PostAsJsonAsync(
    "/api/analytics/clicks",
    request,
    cancellationToken);
```

**Opis fragmentu:** Main API przygotowuje obiekt zdarzenia i wysyła go do Analytics API przez HTTP POST. Dane są serializowane do JSON.

### Przykład kodu – obsługa błędu analityki podczas przekierowania

**Plik:** `src/SiteBite.Api/Controllers/RedirectController.cs`

```csharp
try
{
    await analyticsService.TrackClickAsync(
        link.Id,
        DateTime.UtcNow,
        referrerDomain,
        cancellationToken);
}
catch
{
    // Błąd analityki nie blokuje przekierowania.
}

return Redirect(link.OriginalUrl);
```

**Opis fragmentu:** Wyjątek związany z wysłaniem zdarzenia kliknięcia nie blokuje zwrócenia odpowiedzi HTTP redirect. Dzięki temu użytkownik może przejść na stronę docelową nawet w przypadku problemu z usługą analityczną.


---

## 5. Testowanie – Unit, Integration i End-to-End w CI/CD

**Kryterium:** Wdrożenie uzupełnione testami, w tym testami jednostkowymi i E2E, uruchamianymi w ramach procesu CI/CD.

### Opis

Projekt zawiera testy jednostkowe, integracyjne i end-to-end. Testy jednostkowe sprawdzają logikę poszczególnych komponentów w izolacji. Testy integracyjne weryfikują współpracę backendu z infrastrukturą aplikacji, bazą danych, konfiguracją HTTP i middleware. Testy E2E wykonują rzeczywiste żądania HTTP do uruchomionego środowiska i sprawdzają zachowanie aplikacji z perspektywy klienta.

E2E są uruchamiane w osobnym środowisku Docker Compose, z odrębnymi bazami danych i zasobami. Środowisko testowe nie korzysta z danych produkcyjnych. Po zakończeniu joba CI wykonywane jest sprzątanie testowego projektu Compose i jego wolumenów.

Scenariusze E2E obejmują tworzenie linków, przekierowania, statystyki kliknięć, statystyki dzienne, walidację danych, nagłówki bezpieczeństwa, rate limiting oraz zachowanie Main API w przypadku niedostępności Analytics API.

W potwierdzonym przebiegu GitHub Actions testy E2E zakończyły się powodzeniem: **15 passed, 0 failed**. Oddzielny scenariusz limitowania żądań również zakończył się sukcesem. Raport z CI stanowi dowód wykonania testów w pipeline.

### Przykład kodu – test E2E tworzenia linku i statystyk kliknięć

**Plik:** `tests/SiteBite.E2ETests/AnalyticsE2ETests.cs`

```csharp
[Fact]
public async Task Redirects_ShouldPersistClicksAndReturnLinkAndDailyStatistics()
{
    await using var api = new SiteBiteApiClient();
    var link = await api.CreateLinkAsync("https://example.com/analytics");

    for (var click = 0; click < 2; click++)
    {
        using var redirect = await api.RedirectAsync(link.ShortCode);
        Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
    }

    using var statsResponse = await api.GetStatsAsync(link.Id);
    var stats = await statsResponse.Content
        .ReadFromJsonAsync<LinkStatsResponse>();

    Assert.Equal(HttpStatusCode.OK, statsResponse.StatusCode);
    Assert.NotNull(stats);
    Assert.Equal(2, stats.TotalClicks);
    Assert.Equal(2, stats.ClicksLast7Days);
}
```

**Opis fragmentu:** Test tworzy link, wykonuje dwa przekierowania i pobiera statystyki. Następnie sprawdza status HTTP oraz wartości liczby kliknięć. Test weryfikuje współpracę Main API z Analytics API i bazą danych.

### Przykład kodu – uruchamianie E2E w GitHub Actions

**Plik:** `.github/workflows/ci.yml`

```yaml
- name: Start isolated E2E environment
  run: docker compose --project-name sitebite-e2e \
    --file compose.e2e.yaml up --detach --build

- name: Wait for E2E services
  run: bash tests/e2e/wait-for-healthy.sh

- name: Run E2E tests
  run: dotnet test tests/SiteBite.E2ETests/SiteBite.E2ETests.csproj \
    --configuration Release --filter "Category!=RateLimit"

- name: Clean up isolated E2E environment
  if: always()
  run: docker compose --project-name sitebite-e2e \
    --file compose.e2e.yaml down --volumes --remove-orphans
```

**Opis fragmentu:** Pipeline uruchamia oddzielne środowisko kontenerowe, oczekuje na gotowość usług, wykonuje testy i usuwa zasoby po zakończeniu joba. Warunek `if: always()` zapewnia sprzątanie także w przypadku niepowodzenia testów.


---

## Podsumowanie zgodności z kryteriami oceny

| Kryterium | Element projektu stanowiący dowód |
|---|---|
| CRUD + CI/CD | REST API do zarządzania linkami, baza PostgreSQL, workflow GitHub Actions |
| Bezpieczeństwo transmisji i danych | HTTPS przez Nginx, sekrety w GitHub Secrets, security headers, rate limiting, ograniczona ekspozycja API |
| VM lub Docker | Azure VM Ubuntu, Docker, Docker Compose, trwałe wolumeny |
| Mikroserwisy | Main API i Analytics API komunikujące się przez HTTP, osobne bazy danych |
| Testy w CI/CD | Unit, Integration, E2E; izolowane Compose; raport z udanego przebiegu pipeline |

**Ważne:** Projekt realizuje wdrożenie na VM z wykorzystaniem kontenerów Docker Compose. Nie należy deklarować wykorzystania Terraform/Ansible, ponieważ provisioning maszyny nie był realizowany tymi narzędziami. W opisie bezpieczeństwa należy rozróżnić HTTPS dla transmisji od szyfrowania danych w bazie – nie należy deklarować szyfrowania bazowego storage na poziomie aplikacji bez potwierdzenia konfiguracji.

---

## Materiały i źródła

### Dokumentacja techniczna

1. Microsoft. *ASP.NET Core documentation*. https://learn.microsoft.com/aspnet/core/
2. Microsoft. *Entity Framework Core documentation*. https://learn.microsoft.com/ef/core/
3. Docker. *Docker Compose documentation*. https://docs.docker.com/compose/
4. GitHub. *GitHub Actions documentation*. https://docs.github.com/actions
5. GitHub. *Using secrets in GitHub Actions*. https://docs.github.com/actions/security-for-github-actions/security-guides/using-secrets-in-github-actions
6. Microsoft. *Azure Virtual Machines documentation*. https://learn.microsoft.com/azure/virtual-machines/
7. PostgreSQL Global Development Group. *PostgreSQL Documentation*. https://www.postgresql.org/docs/
8. Nginx. *Nginx documentation*. https://nginx.org/en/docs/

### Repozytorium projektu

- **SiteBite – repozytorium główne:** [wstaw link do repozytorium GitHub]

Repozytorium zawiera kod źródłowy Main API, Analytics API, frontend, konfigurację Docker, pliki CI/CD oraz testy. Jeśli poszczególne komponenty znajdują się w osobnych repozytoriach, należy wymienić je tutaj oddzielnie i dodać odpowiednie odnośniki.

---

*Datę dostępu do dokumentacji należy uzupełnić zgodnie z datą przygotowania finalnego sprawozdania.*
