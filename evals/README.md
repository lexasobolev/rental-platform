# Evals

## agent/ — evals of the development process (run after big harness changes)
Each task: `agent/<name>/task.md` (story text), `base-commit` (git sha to start from), `tests/` (hidden acceptance tests
copied in after the agent finishes). Run each task 2–3 times on the old and the new harness and compare:
hidden tests passed, reviewer score, iterations, tokens. Keep 1–2 tasks out of sight while tuning prompts
(hold-out set) to avoid overfitting the harness to the eval.

Start collecting tasks after 1–2 epics: reuse finished stories (base commit = commit before the story).

## product/ — evals of AI features (story E7-3)
Datasets + expected outputs for LLM features (natural-language search → filters, description generation,
scam detection), run in CI on every prompt/model change.
