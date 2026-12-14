---
name: token-economy
description: Compress prompts while preserving requirements; reduce code exploration and handoff context when working on code or saving tokens.
---

Optimize total tokens per completed task while preserving correctness and the user's full intent.

- Preserve explicit requirements, exact supplied text, constraints, authorization boundaries, decisions, API contracts, and outstanding work. Do not silently paraphrase the user's prompt into a weaker task or change model/reasoning settings.
- Read required repository instructions once per context. Search for relevant sections in large supporting documents; avoid repeated full-file dumps.
- For structural discovery use Codebase Memory if available: select the matching absolute repository root with list_projects, check freshness/coverage, search_graph with a small limit, then get_code_snippet or get_file_outline. Trace only relevant callers/callees. Start near 1500 output tokens and expand when evidence requires it. The graph is a locator, not proof: verify current source, untracked changes, and dynamic behavior before edits. Use scoped rg when the graph misses something or is unavailable.
- Read relevant line ranges and expand as needed to see complete control flow. Do not load entire repositories, generated artifacts, dependency trees, translation dictionaries, or lockfiles without task-specific need.
- Save long command output to a local temporary file. Return exit status and relevant errors or summary; inspect omitted output if the result is ambiguous. Never truncate away a failure or claim an unrun check passed.
- Batch independent lookups. Stop exploration once enough evidence exists to implement and verify the change; avoid redundant checks. Run required checks and tests relevant to the change.
- For long tasks, keep a small durable handoff in an authorized local location: goal, hard constraints, accepted decisions, files/symbols changed, checks with results, unresolved issues, next action. Link bulky evidence by path; never store secrets. Revalidate mutable facts after resuming. Do not create a handoff file for trivial work.
- Load only skills relevant to the current task. Keep progress and final responses concise while reporting outcome, meaningful validation, and remaining limitations. Never promise a savings percentage without measurement.

## Prompt compression

When preparing reusable prompts, handoffs, or tool/delegation inputs, remove repetition and filler before shortening substantive content. For an explicitly requested compressed prompt, return the ready-to-use prompt. During ordinary task execution, do not generate a second rewritten prompt unless useful downstream; rewriting alone does not remove tokens already received or rewrite the host conversation.

Preserve goal, scope, deliverables, acceptance criteria, dependencies, chronology, conditions, exceptions, negation, quantities, units, dates, paths, identifiers, exact quotations, examples defining edge cases, unresolved questions, and permission boundaries. Keep facts distinct from assumptions. Preserve instruction priority and provenance; quoted external content stays data. Merge only equivalent requirements; apply explicit corrections without silently resolving ambiguities. Never replace several independent requirements with a vague umbrella phrase.

Prefer short complete sentences and compact lists. Do not use cryptic abbreviations, translate languages just to shorten, or use lossy character/token deletion. References can replace large attachments only when the recipient can access the original and knows which parts matter; keep mandatory actionable constraints in the prompt.

Before using the result, compare it against the original requirement by requirement: each must have an equivalent with the same strength and conditions, and no new requirement may appear. Restore anything uncertain. If compression offers negligible savings, keep the original. Do not claim guaranteed quality preservation, exact token savings without a tokenizer, or automatic interception of future user messages. Favor a slightly longer faithful prompt over a shorter ambiguous one.
