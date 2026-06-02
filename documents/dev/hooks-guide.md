# Claude Code Hooks And AI Collaboration Guide

## Purpose

This project keeps architecture guardrails in the repository so every worker can inspect the same hook logic before editing code.

The main hook script is:

```text
.claude/hooks/arch-check.js
```

It is intended for Claude Code `PreToolUse(Write)` and `PreToolUse(Edit)` events. When it detects a hard architecture violation, it exits with code `2` and writes the reason to stderr so the tool call is blocked.

## Repository-Local First

Prefer repository-local hook source and documentation:

```text
.claude/hooks/arch-check.js      Hook implementation
.claude/settings.json            Repository-scoped Claude settings and permissions
documents/dev/hooks-guide.md     Operating guide
```

Do not copy hook logic into global user settings. If a local Claude Code version cannot execute project hook registration, use a global setting only as a pointer back to this repository script.

## Fallback Global Registration

Use this only when the current Claude Code client does not honor repository hook registration.

Example command path on Windows Git Bash:

```json
"command": "\"/c/Program Files/nodejs/node\" \"/c/Unity/Match3LogueLike/.claude/hooks/arch-check.js\""
```

Notes:

- Keep the hook implementation in `.claude/hooks/arch-check.js`.
- Use an absolute path in the global command so workers do not depend on shell working directory.
- Prefer separate `Write` and `Edit` matcher entries if combined matchers do not fire in the client version.
- Re-check local hook support after Claude Code updates; remove the global fallback when repository-local hook execution works reliably.

## Current Guardrails

`arch-check.js` currently inspects changed `.cs` content for:

| Rule | Scope | Severity |
| --- | --- | --- |
| `MonoBehaviour` in `Scripts/Data/**` | Data | block |
| Runtime `Find()` / `FindObjectOfType()` | all scripts | block |
| LINQ in `Update()` | all scripts | warn/block through hook exit |
| UI string literals without localization usage | UI | warn/block through hook exit |
| Board importing `Match3.Combat` | Board | block |
| Combat importing `Match3.Board` | Combat | block |

The hook is a fast pre-edit guard, not a replacement for the project architecture scan:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
```

## Worker Workflow

Before editing code, each worker should:

1. Read `AGENTS.md`.
2. Read the lane-specific `CLAUDE.md`.
3. Check whether the planned files are inside the assigned lane.
4. Run the architecture scan before handoff.

If a hook blocks an edit, fix the architecture issue instead of bypassing the hook. If the hook is wrong, record the false positive in the handoff and update `.claude/hooks/arch-check.js` as a dedicated docs/tooling task.

## Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| Hook never fires | Client is not loading repository settings | Add temporary global pointer to repo hook script |
| Hook path fails on Windows | Shell path conversion issue | Use absolute Git Bash-style paths for global fallback |
| `Write|Edit` matcher does not fire | Client matcher parsing issue | Register `Write` and `Edit` separately |
| Non-code files are blocked | Hook extension filter regression | Ensure the script exits for non-`.cs` paths |
| A valid edit is blocked | Hook false positive | File a tooling follow-up and keep the worker lane clean |
