# SiteBite E2E tests

These tests use real HTTP calls against a local SiteBite Compose deployment. They reject non-loopback `SITEBITE_API_URL` values to prevent accidental calls to a remote or production API.

## Run locally (PowerShell)

From the repository root:

```powershell
$env:SITEBITE_CREATE_LINK_PERMIT_LIMIT = '1000'
docker compose --project-name sitebite-e2e --file compose.e2e.yaml up -d --build
$env:SITEBITE_API_URL = 'http://localhost:8081'
$env:SITEBITE_COMPOSE_PROJECT = 'sitebite-e2e'
dotnet test tests/SiteBite.E2ETests/SiteBite.E2ETests.csproj --configuration Release --filter 'Category!=RateLimit'

$env:SITEBITE_CREATE_LINK_PERMIT_LIMIT = '5'
docker compose --project-name sitebite-e2e --file compose.e2e.yaml up -d --no-deps --force-recreate sitebite-api
dotnet test tests/SiteBite.E2ETests/SiteBite.E2ETests.csproj --configuration Release --filter 'Category=RateLimit'
```

Wait for `docker compose ... ps` to show PostgreSQL, Analytics API, and Main API as healthy before the first test command. The resilience test stops and restarts only the `analytics-api` service in the fixed `sitebite-e2e` project.

Run the existing fast and integration suites separately:

```powershell
dotnet test tests/SiteBite.UnitTests/SiteBite.UnitTests.csproj --configuration Release
dotnet test tests/SiteBite.IntegrationTests/SiteBite.IntegrationTests.csproj --configuration Release
```

When you are done and want to remove only this disposable test environment and its data volume:

```powershell
docker compose --project-name sitebite-e2e --file compose.e2e.yaml down --volumes --remove-orphans
```

The rate-limit test runs separately because the Main API limits each source IP to five link creations per minute. E2E Compose raises that limit for functional tests, then recreates Main API with the production value for the dedicated rate-limit test.
