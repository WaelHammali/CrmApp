# CrmApp — a CRM built as Dapr microservices on Kubernetes

A small CRM (clients, contacts, sales pipeline, tasks) split into four independently
deployable services that talk to each other through [Dapr](https://dapr.io), with a
dedicated administration area (user management, audit log, service health).

## Architecture

```
                                   ┌─────────────────────────────┐
                                   │            Users             │
                                   └──────────────┬────────────────┘
                                                  │ HTTP (the only service exposed)
                                                  ▼
                                   ┌─────────────────────────────┐
                                   │       Web  (ASP.NET MVC)     │
                                   │  Login, dashboard, CRUD UI,  │
                                   │  Admin area (users, audit,   │
                                   │  health)                     │
                                   └───┬───────────┬───────────┬──┘
                                       │           │           │
                     Dapr service      │           │           │ Dapr service
                     invocation        │           │           │ invocation
                        ┌──────────────┘           │           └──────────────┐
                        ▼                          │                          ▼
            ┌───────────────────────┐              │              ┌───────────────────────┐
            │   Identity.Api         │              │              │      Crm.Api           │
            │  Users, roles,         │              │              │  Clients, Contacts,    │
            │  password hashing,     │              │              │  Opportunities,        │
            │  access tokens         │              │              │  Activities            │
            │  DB: CrmApp_Identity   │              │              │  DB: CrmApp_Crm        │
            └───────────┬────────────┘              │              └───────────┬─────────────┘
                        │ Dapr pub/sub (Redis)       │ Dapr pub/sub (Redis)     │
                        │ topic: audit-events        │ topic: audit-events      │
                        └─────────────┬──────────────┴─────────────┬────────────┘
                                      ▼                            │
                          ┌───────────────────────┐                │
                          │      Audit.Api          │◄──────────────┘ Dapr service invocation
                          │  Who did what, when,    │   (Web reads the log for the Admin area)
                          │  success/failure        │
                          │  DB: CrmApp_Audit       │
                          └─────────────────────────┘
```

- **Only Web is reachable from outside the cluster.** Identity/CRM/Audit are only reachable
  through their Dapr sidecar, and (in Kubernetes) a Dapr `Configuration` access-control policy
  per service restricts that to "Web only" — enforced with real mTLS, not just convention.
- **Each service owns its database.** No cross-database joins. Where one service needs another's
  data (e.g. showing a user's name next to an `OwnerId` on an opportunity), Web composes it by
  calling both services and joining in memory ("API composition").
- **Audit events are fire-and-forget.** Identity and CRM publish to Redis via Dapr pub/sub on
  sign-ins and every create/update/delete; Audit only ever *receives* events asynchronously, it's never called
  synchronously by anyone except Web's read-only Admin audit-log page.

## Run it locally (no Kubernetes, fastest loop)

Prerequisites: .NET 10 SDK, Docker, the [Dapr CLI](https://docs.dapr.io/getting-started/install-dapr-cli/)
(`dapr init` once, to set up the local Redis/placement/scheduler containers).

1. Start SQL Server (one container, three databases — same instance used for dev and tests):
   ```
   docker run -d --name crmapp-sql -p 1433:1433 \
     -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<choose one, do not commit it>' \
     mcr.microsoft.com/mssql/server:2022-latest
   ```
2. Apply the schema (idempotent, safe to re-run; never drops data):
   ```
   docker exec -i crmapp-sql /opt/mssql-tools18/bin/sqlcmd -C -U sa -P '<password>' -i /dev/stdin < db/identity.sql
   docker exec -i crmapp-sql /opt/mssql-tools18/bin/sqlcmd -C -U sa -P '<password>' -i /dev/stdin < db/crm.sql
   docker exec -i crmapp-sql /opt/mssql-tools18/bin/sqlcmd -C -U sa -P '<password>' -i /dev/stdin < db/audit.sql
   ```
3. Launch all four services + Dapr sidecars from the repo root:
   ```
   export SA_PASSWORD='<same password as step 1>'
   dapr run -f dapr.yaml
   ```
4. Open http://localhost:5217 — first run asks you to create the administrator account.

Local dev intentionally runs without the Dapr access-control `Configuration` policies (see the
comment at the top of `dapr.yaml`): self-hosted Dapr has no mTLS by default, so an appId-based
policy would block every caller, including legitimate ones. Those policies are real in Kubernetes.

## Run the automated tests

```
export SA_PASSWORD='<the SQL Server password from above>'   # crmapp-sql must be running
dotnet test tests/Crm.Tests
```

Covers: Web controllers (mocked Dapr clients — login flow, self-lockout protection, duplicate-email
handling, audit filtering, dashboard composition) and real Dapper/SqlClient repository + HTTP
endpoint tests against dedicated `*_Test` databases on the same SQL Server instance.

## Deploy to a local Kubernetes cluster (kind)

Prerequisites: Docker, [kind](https://kind.sigs.k8s.io/), `kubectl`, the Dapr CLI.

1. Create the cluster and install the Dapr control plane (this is what provides real mTLS,
   unlike the local `dapr run` above):
   ```
   kind create cluster --name crmapp --config k8s/kind-cluster.yaml
   dapr init -k
   ```
2. Build the four images directly into kind's node (no registry needed for a local cluster):
   ```
   docker build -f src/Identity.Api/Dockerfile -t crmapp-identity:local src/Identity.Api
   docker build -f src/Crm.Api/Dockerfile       -t crmapp-crm:local      src/Crm.Api
   docker build -f src/Audit.Api/Dockerfile     -t crmapp-audit:local    src/Audit.Api
   docker build -f src/Web/Dockerfile           -t crmapp-web:local      src/Web
   kind load docker-image crmapp-identity:local crmapp-crm:local crmapp-audit:local crmapp-web:local --name crmapp
   ```
3. Create the namespace and the SQL password secret (never commit the real password —
   `k8s/sql-secret.example.yaml` is a template, not a real secret):
   ```
   kubectl apply -f k8s/00-namespace.yaml
   kubectl create secret generic sql-secret -n crmapp \
     --from-literal=sa-password="$(openssl rand -base64 24)"
   ```
4. Apply everything else, in order (SQL + its PVC, the idempotent schema Job, Redis, the Dapr
   Components/Configurations, then the four services):
   ```
   kubectl apply -f k8s/01-sql.yaml
   kubectl apply -f k8s/02-sql-schema-configmap.yaml -f k8s/03-sql-schema-job.yaml
   kubectl apply -f k8s/04-redis.yaml
   kubectl apply -f k8s/05-dapr-components.yaml -f k8s/06-dapr-configs.yaml
   kubectl apply -f k8s/07-identity.yaml -f k8s/08-crm.yaml -f k8s/09-audit.yaml -f k8s/10-web.yaml
   ```
5. Wait for everything to come up, then check every pod is healthy:
   ```
   kubectl -n crmapp get pods -w
   ```
6. Open http://localhost:8080 (mapped by `k8s/kind-cluster.yaml` to the cluster's NodePort 30080).

### Tearing it down

```
kind delete cluster --name crmapp
```

## Project structure

```
src/
  Web/           ASP.NET Core MVC — the only service users talk to directly
  Identity.Api/  Users, roles, password hashing, access tokens     (owns CrmApp_Identity)
  Crm.Api/       Clients, Contacts, Opportunities, Activities       (owns CrmApp_Crm)
  Audit.Api/     Who-did-what audit log, fed by Dapr pub/sub        (owns CrmApp_Audit)
tests/
  Crm.Tests/     xUnit — Web controller unit tests + repository/endpoint integration tests
db/              One idempotent .sql schema script per service
dapr/            Dapr Components used by local dev (`dapr run -f dapr.yaml`)
k8s/             Kubernetes manifests, applied in filename order (00-, 01-, 02-, ...)
```

## Roles

- **Admin**: everything User can do, plus user management, the audit log, and the service
  health dashboard. An admin cannot deactivate or demote their own account (self-lockout guard).
- **Vice admin**: everything User can do, plus creating, editing and assigning tasks.
- **User**: clients, contacts and opportunities. Sees and comments on everyone's tasks, but only
  completes their own and cannot create or assign any. Done tasks move to the History tab.
