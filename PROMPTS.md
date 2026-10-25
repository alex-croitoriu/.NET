# PROMPTS.md

## 1. Write the cqrs skill and refactor the slices into commands/queries
- **Prompt:** "edit <.claude/skills/cqrs/SKILL.md> and add the skill (prompt you need for cqrs specs) required and all you should need to follow the requirements from <Assignment2.docx.md>. Do this only for cqrs skill" / "/cqrs" / "/cqrs" / "rewrite cqrs skill for the new code" / "/cqrs"
- **Skill used:** cqrs
- **Result:** First /cqrs run refactored the old sync codebase (build + checks passed). After the repo was replaced by a tree with async repositories, `Create` factories and `/api/v1` versioning, the second /cqrs run was stopped because the skill no longer matched; the rewritten skill's run produced 7 commands, 4 queries, 11 async handlers, Result type and DI registration with 0 warnings, all 10 checks passing and the HTTP test OK (publish/delete conflicts now 409, 404 now has a ProblemDetails body).
- **Skill change / why:** none
