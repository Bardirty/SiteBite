# SiteBite

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-7-3178C6?logo=typescript&logoColor=white)
![Vite](https://img.shields.io/badge/Vite-646CFF?logo=vite&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-18-4169E1?logo=postgresql&logoColor=white)
![Docker Compose](https://img.shields.io/badge/Docker_Compose-2496ED?logo=docker&logoColor=white)
![GitHub Actions](https://img.shields.io/badge/GitHub_Actions-2088FF?logo=githubactions&logoColor=white)
![Azure VM](https://img.shields.io/badge/Azure_VM-0078D4?logo=microsoftazure&logoColor=white)
![Nginx](https://img.shields.io/badge/Nginx-009639?logo=nginx&logoColor=white)

SiteBite skraca długie adresy URL i pozwala zarządzać linkami z poziomu przeglądarki. Aplikacja udostępnia też statystyki kliknięć, takie jak liczba wejść dzisiaj, w ostatnich 7 i 30 dniach oraz wykres dzienny.

## Funkcje

- Tworzenie, wyświetlanie, edycja i usuwanie krótkich linków.
- Przekierowanie z krótkiego kodu na adres docelowy.
- Panel linków i statystyk kliknięć.
- Sesja przeglądarki identyfikuje zestaw linków; aplikacja nie wymaga konta użytkownika.
- Walidacja adresów, limit tworzenia linków i endpoint zdrowia `/health`.

## Architektura

```mermaid
flowchart LR
    Browser[Przeglądarka] -->|HTTPS| Nginx[Nginx]
    Nginx -->|statyczny frontend| Web[React + TypeScript]
    Nginx -->|API i przekierowania| Main[Main API · ASP.NET Core]
    Main -->|linki| Db[(PostgreSQL)]
    Main -->|zdarzenia i zapytania o statystyki| Analytics[Analytics API · ASP.NET Core]
    Analytics -->|zdarzenia kliknięć| Db
```

Frontend komunikuje się z Main API. API obsługuje linki i przekierowania, a Analytics API zapisuje kliknięcia oraz oblicza statystyki. W konfiguracji produkcyjnej usługi korzystają z PostgreSQL; publiczny ruch HTTPS przechodzi przez Nginx, a port Main API jest publikowany lokalnie na maszynie.

### Główne endpointy

| Endpoint | Zastosowanie |
| --- | --- |
| `POST /api/links` | Utworzenie krótkiego linku |
| `GET /api/links` i `GET /api/links/{id}` | Lista linków bieżącej sesji i szczegóły linku |
| `PUT /api/links/{id}` i `DELETE /api/links/{id}` | Edycja i usunięcie linku |
| `GET /{shortCode}` | Przekierowanie do adresu docelowego |
| `GET /api/analytics/links/{id}/stats` | Zbiorcze statystyki kliknięć |
| `GET /api/analytics/links/{id}/stats/daily` | Statystyki dzienne z ostatnich 30 dni |

## Stos technologiczny

- **Backend:** C#, .NET 10, ASP.NET Core, Entity Framework Core, PostgreSQL.
- **Frontend:** React, TypeScript, Vite.
- **Uruchamianie i wdrożenie:** Docker Compose, Azure VM, Nginx, GitHub Container Registry.
- **Automatyzacja:** GitHub Actions.

## CI/CD i testy

GitHub Actions buduje backend, uruchamia testy jednostkowe i integracyjne, sprawdza frontend przez lint i build oraz wykonuje testy E2E w odizolowanym środowisku Docker Compose. Po udanym CI na `main` workflow publikuje obrazy backendu do GHCR. Osobny workflow wdraża aplikację na Azure VM przez SSH i aktualizuje frontend obsługiwany przez Nginx.

Projekt obejmuje testy jednostkowe, integracyjne i end-to-end. Testy E2E sprawdzają między innymi CRUD linków, przekierowania, statystyki, walidację, nagłówki bezpieczeństwa i rate limiting.

## Bezpieczeństwo i ograniczenia

- Linki w panelu są przypisane do klucza sesji przechowywanego w ciasteczku `HttpOnly`; w środowisku produkcyjnym ciasteczko ma też flagę `Secure`.
- Tworzenie linków jest ograniczane przez rate limiting, a API dodaje nagłówki bezpieczeństwa.
- Żądanie zapisania kliknięcia jest synchroniczne. Jeśli Analytics API nie odpowiada, przekierowanie nadal działa, ale kliknięcie może nie trafić do statystyk.

## Struktura repozytorium

- `src/SiteBite.Api` – Main API, CRUD, sesje i przekierowania.
- `src/SiteBite.Analytics.Api` – zapis kliknięć i endpointy statystyk.
- `src/SiteBite.Infrastructure` – logika usług i dostęp do danych.
- `src/sitebite-client` – aplikacja React.
- `tests` – testy jednostkowe, integracyjne i E2E.
