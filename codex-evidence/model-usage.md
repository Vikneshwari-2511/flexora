# Model and Reasoning-Effort Usage

## Objective

Select appropriate models and reasoning-effort levels according
to task complexity, risk and expected value.

## Selection Strategy

| Task Category | Suggested Effort |
|---|---|
| Formatting | Low |
| Basic documentation | Low |
| Simple UI components | Low |
| Standard CRUD operations | Medium |
| API integration | Medium |
| Unit test generation | Medium |
| Database architecture | High |
| Multi-tenancy | High |
| Authorization | High |
| Complex debugging | High |
| Critical architectural decisions | Extra High, if available |

## Actual Usage Log

| Task ID | Date | Task | Model | Effort | Justification | Outcome |
|---|---|---|---|---|---|---|
| D01-001 | 2026-12-21 | Foundation session, model selector | GPT-6.3 Astra | Light | Selection rationale was not recorded | [Visible setting](screenshots/D01-001-model-selection.png) |

### Evidence limits

The screenshot records a UI selection at one point during setup. It cannot establish settings for every response. The strategy table is planning guidance. Later task-level model names, effort levels and switching decisions are unverified. Commit messages and test results do not establish model usage.

For future sessions, capture the actual setting, the task-specific reason and the outcome together. Use the [task template](task-template.md) and redact personal details before publishing.

## Evaluation Guidelines

- Use available models appropriate to the task.
- Avoid unnecessary reasoning effort for routine tasks.
- Increase effort when complexity or risk warrants it.
- Document unsuccessful attempts and model changes.
- Evaluate generated solutions independently.
- Record actual settings without assumptions.