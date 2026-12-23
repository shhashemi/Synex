# Synex — Progress

## Step status

- `A1` — done
- `A2` — done
- `B1` — done
- `B2` — done
- `B3` — done (this commit)
- `B4` — next

## Decisions / assumptions

- `Synex.Core.Settings.KeyValues`: mirrors the B2 INI design. `KvLine`
  (abstract) with `KvRawLine` (blank/comment/brace/block-header/
  unrecognized, kept verbatim) and `KvEntryLine` (`"key" "value"`, with
  `RawPrefix`/`Value`/`RawSuffix` split at the value's quotes so an
  unmodified entry re-renders byte-identical and an update only touches
  the value text). `KeyValuesDocument.Parse`/`Render` track newline style
  and trailing-newline presence like `IniDocument`.
- Deliberately **not** a general KeyValues grammar: assumes the common
  machine-written shape (one brace/token-pair per line). Anything that
  doesn't match that shape (multi-token lines, braces with no preceding
  key, unmatched closing braces, tokens spanning lines) is preserved as an
  opaque raw line rather than rejected or crashing — tolerant by design,
  same philosophy as B2.
- Nesting is tracked with a path stack during parsing: a lone quoted token
  on its own line is a pending block-header key, consumed by the next
  `{`; `}` pops one level. A root-level entry with no enclosing block gets
  a single-segment path.
- `Value` is the literal text between quotes, not unescaped (same
  VERIFY-style caveat as B2's inline comments) — flagged in code for
  re-check against real CS2 files at C1/C3.
- Local verification: `Synex.Core` (now including the KeyValues
  parser/writer) builds cleanly offline (0 errors/warnings); hand-traced
  every new test case against the parser logic the same way as B2, since
  nuget.org is still blocked for running the actual xunit tests locally.

## VERIFY

- VERIFY: confirm CI is green for this push, in particular
  `KeyValuesDocumentTests` (nested round trip, selective nested update,
  duplicate-key tolerance, unmatched brace, root-level entry, empty file).
- VERIFY (carried from B2, now also applies here): confirm against real
  CS2 vcfg/txt samples once available (C1/C3) that the one-token-per-line
  shape and no-inline-escaped-quotes assumptions hold.

## Files created by B3

- `src/Synex.Core/Settings/KeyValues/KvLine.cs`
- `src/Synex.Core/Settings/KeyValues/KeyValuesDocument.cs`
- `tests/Synex.Tests/Settings/KeyValues/KeyValuesDocumentTests.cs`
