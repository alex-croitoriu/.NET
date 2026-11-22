import { defineConfig } from 'orval'

// The API serves its OpenAPI document in Development only (Program.cs → MapOpenApi).
// Start it first: `dotnet run` from the repo root. Override with OPENAPI_URL for another port.
const OPENAPI_URL = process.env.OPENAPI_URL ?? 'http://localhost:5080/openapi/v1.json'

type Schema = { type?: string | string[]; pattern?: string; [key: string]: unknown }

/** System.Text.Json's web defaults accept numbers as strings, so numbers are typed
 *  ["number","string"] / ["integer","string"]. Responses always carry numbers; type them as such. */
function numbersOnly(node: unknown): void {
  if (!node || typeof node !== 'object') return
  if (Array.isArray(node)) return node.forEach(numbersOnly)
  const schema = node as Schema
  const numeric = Array.isArray(schema.type) && schema.type.some((t) => t === 'number' || t === 'integer')
  if (numeric && Array.isArray(schema.type) && schema.type.includes('string')) {
    schema.type = schema.type.filter((t) => t !== 'string')
    if (schema.type.length === 1) schema.type = schema.type[0]
    delete schema.pattern
  }
  Object.values(schema).forEach(numbersOnly)
}

export default defineConfig({
  campusMarket: {
    input: {
      target: OPENAPI_URL,
      override: {
        transformer: (spec) => {
          // axios already has baseURL '/api' (src/shared/api/http.ts): drop that prefix from every path.
          spec.paths = Object.fromEntries(
            Object.entries(spec.paths ?? {}).map(([path, item]) => [path.replace(/^\/api(?=\/)/, ''), item]),
          )
          numbersOnly(spec.paths)
          numbersOnly(spec.components)
          return spec
        },
      },
    },
    output: {
      mode: 'tags-split',
      target: 'src/shared/api/generated',
      schemas: 'src/shared/api/generated/model',
      client: 'react-query',
      httpClient: 'axios',
      clean: true,
      override: {
        mutator: { path: 'src/shared/api/http.ts', name: 'http' },
        query: { signal: true },
      },
    },
  },
})
