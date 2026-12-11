// Ports of the API and dev server that playwright.config.ts starts for the e2e tests, next to the usual
// 5080 / 5173 so a running `dotnet run` / `npm run dev` (and its database) is never touched.
export const API_URL = 'http://localhost:5081'
export const WEB_URL = 'http://localhost:5174'
