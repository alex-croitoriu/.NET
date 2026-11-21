#!/usr/bin/env node
/**
 * Claude Code Stop hook (configured in .claude/settings.json).
 *
 * When Claude finishes a turn with uncommitted changes under web/, run `npm run check` there
 * (typecheck + oxlint import/boundary rules + canonical Tailwind classes). On failure, exit 2: Claude
 * Code shows stderr to Claude, which keeps working until the checks pass. Turns that don't touch
 * web/ cost nothing.
 */
import { spawnSync } from 'node:child_process'
import { existsSync, readFileSync } from 'node:fs'
import { join } from 'node:path'

let input = {}
try {
  input = JSON.parse(readFileSync(0, 'utf8') || '{}')
} catch {
  // No or invalid JSON on stdin: run the check anyway.
}

// Already continuing because of this hook: don't block a second time (prevents an endless loop if
// something can't be fixed in-session; the failure was already reported once).
if (input.stop_hook_active) process.exit(0)

const root = process.env.CLAUDE_PROJECT_DIR || process.cwd()
const web = join(root, 'web')

const status = spawnSync('git', ['status', '--porcelain', '--', 'web'], { cwd: root, encoding: 'utf8', shell: process.platform === 'win32' })
if (status.status !== 0 || status.stdout.trim() === '') process.exit(0)

if (!existsSync(join(web, 'node_modules'))) {
  console.error('web/ has changes but dependencies are not installed: run `npm install` in web/, then `npm run check`.')
  process.exit(0)
}

const check = spawnSync('npm', ['run', '--silent', 'check'], { cwd: web, encoding: 'utf8', shell: true })
if (check.status === 0) process.exit(0)

const output = `${check.stdout ?? ''}${check.stderr ?? ''}`.trim().split('\n').slice(-60).join('\n')
console.error(
  'Frontend checks failed (`npm run check` in web/: typecheck, oxlint rules, canonical Tailwind classes).\n' +
    'Fix these before finishing. For Tailwind classes, `npm run lint:tailwind:fix` rewrites them.\n\n' +
    output,
)
process.exit(2)
