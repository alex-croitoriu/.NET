# CampusMarket web

React client for the CampusMarket API. Conventions and rules: [CLAUDE.md](./CLAUDE.md).

```bash
# 1. API (repo root): serves http://localhost:5080 and /openapi/v1.json in Development
dotnet run

# 2. Web
cd web
npm install
npm run gen:api   # only after backend API changes
npm run dev       # http://localhost:5173 — /api is proxied to the API
```

Pages: `/listings`, `/login`, `/register`, `/reservations` (signed in), `/styleguide`.
