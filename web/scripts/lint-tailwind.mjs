#!/usr/bin/env node
/**
 * Fails when src/ uses a Tailwind class that has a canonical form (the same check as Tailwind
 * IntelliSense's `suggestCanonicalClasses`), e.g. `aspect-[4/3]` → `aspect-4/3`,
 * `min-w-[8rem]` → `min-w-32`, `[scrollbar-width:none]` → `scrollbar-none`.
 *
 *   npm run lint:tailwind        report (exit 1 if anything is found)
 *   npm run lint:tailwind:fix    rewrite in place
 *
 * Uses the installed Tailwind compiler and this project's theme (src/index.css), so scale values
 * resolve exactly as in the build. Only classes inside string literals are checked (className,
 * cn(), cva()), so JavaScript such as `!blur` is never mistaken for a class.
 *
 * Also fails on Tailwind directives written inside CSS comments in src/index.css (e.g. "uses @theme
 * inline"): the Tailwind VS Code extension (0.16) parses them as real at-rules and then reports a
 * false "at-rule or selector expected" further down the file.
 */
import { readFileSync, readdirSync, statSync, writeFileSync } from 'node:fs'
import { createRequire } from 'node:module'
import { dirname, extname, join, relative } from 'node:path'
import { fileURLToPath } from 'node:url'

const web = join(dirname(fileURLToPath(import.meta.url)), '..')
const src = join(web, 'src')
const fix = process.argv.includes('--fix')

const require = createRequire(join(web, 'package.json'))
const { __unstable__loadDesignSystem } = require('@tailwindcss/node')
const { Scanner } = require('@tailwindcss/oxide')

const design = await __unstable__loadDesignSystem(readFileSync(join(src, 'index.css'), 'utf8'), { base: src })

function sourceFiles(dir, out = []) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name)
    if (statSync(path).isDirectory()) {
      if (name !== 'generated') sourceFiles(path, out)
    } else if (['.ts', '.tsx'].includes(extname(name))) {
      out.push(path)
    }
  }
  return out
}

/** Where the string literal opening at `start` closes (its closing quote, or the end of the line or file). */
function stringEnd(code, start) {
  const quote = code[start]
  let i = start + 1
  while (i < code.length && code[i] !== quote) {
    // A quote string can't span lines; stop there so stray apostrophes in JSX text stay contained.
    if (quote !== '`' && code[i] === '\n') break
    i += code[i] === '\\' ? 2 : 1
  }
  return i
}

/** [start, end) ranges of string and template literals, skipping comments. */
function stringRanges(code) {
  const ranges = []
  let i = 0
  while (i < code.length) {
    const c = code[i]
    const next = code[i + 1]
    if (c === '/' && next === '/') {
      i = code.indexOf('\n', i)
      if (i === -1) break
    } else if (c === '/' && next === '*') {
      i = code.indexOf('*/', i + 2)
      if (i === -1) break
      i += 2
    } else if (c === '"' || c === "'" || c === '`') {
      const end = stringEnd(code, i)
      ranges.push([i, end])
      i = end + 1
    } else {
      i++
    }
  }
  return ranges
}

const scanner = new Scanner({ sources: [] })
const findings = []

for (const file of sourceFiles(src)) {
  const code = readFileSync(file, 'utf8')
  const strings = stringRanges(code)
  const inString = (pos) => strings.some(([start, end]) => pos > start && pos < end)

  for (const { candidate, position } of scanner.getCandidatesWithPositions({ content: code, extension: extname(file).slice(1) })) {
    if (!inString(position)) continue
    const [css] = design.candidatesToCss([candidate])
    if (!css) continue // not a Tailwind class
    const [canonical] = design.canonicalizeCandidates([candidate])
    if (!canonical || canonical === candidate) continue
    findings.push({ file, line: code.slice(0, position).split('\n').length, position, from: candidate, to: canonical })
  }
}

// Tailwind directives mentioned inside comments of the theme file (see header).
const css = readFileSync(join(src, 'index.css'), 'utf8')
const directiveInComment = []
for (const comment of css.matchAll(/\/\*[\s\S]*?\*\//g)) {
  for (const directive of comment[0].matchAll(/@(theme|utility|custom-variant|variant|apply|plugin|source|config|reference|tailwind)\b/g)) {
    const offset = comment.index + directive.index
    directiveInComment.push(`src/index.css:${css.slice(0, offset).split('\n').length}  "${directive[0]}" inside a comment`)
  }
}
if (directiveInComment.length > 0) {
  console.log(directiveInComment.join('\n'))
  console.error(
    `\n${directiveInComment.length} Tailwind directive(s) inside CSS comments. The Tailwind VS Code extension parses ` +
      'them as real at-rules and reports false errors; reword without the "@" (e.g. "inline theme block").',
  )
  process.exit(1)
}

if (findings.length === 0) {
  console.log('lint:tailwind: all classes are canonical')
  process.exit(0)
}

for (const f of findings) console.log(`${relative(web, f.file)}:${f.line}  ${f.from}  →  ${f.to}`)

if (!fix) {
  console.error(`\n${findings.length} non-canonical Tailwind class(es). Run \`npm run lint:tailwind:fix\` to rewrite them.`)
  process.exit(1)
}

// Rewrite from the end of each file so earlier positions stay valid.
const byFile = Map.groupBy(findings, (f) => f.file)
for (const [file, list] of byFile) {
  let code = readFileSync(file, 'utf8')
  for (const f of list.sort((a, b) => b.position - a.position)) {
    code = code.slice(0, f.position) + f.to + code.slice(f.position + f.from.length)
  }
  writeFileSync(file, code)
}
console.log(`\nRewrote ${findings.length} class(es) in ${byFile.size} file(s).`)
