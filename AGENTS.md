# AGENTS.md

# Flexora by AGAM

## 1. Project Overview

Flexora is a modular, multi-tenant SaaS platform designed to help
small businesses establish their digital presence with minimal
upfront investment.

Business owners can independently select, activate and deactivate
features according to their business requirements.

The platform follows a subscription-based business model.

## 2. Development Objectives

- Build a maintainable full-stack SaaS application.
- Support multiple independent businesses.
- Maintain strict tenant data isolation.
- Enable modular feature subscriptions.
- Minimize infrastructure and operational costs.
- Provide a self-service onboarding experience.
- Maintain a runnable local development environment.
- Document significant engineering decisions.

## 3. Technology Stack

### Backend

- ASP.NET Core Web API
- C#
- Entity Framework Core
- PostgreSQL 17
- ASP.NET Core Identity

### Frontend

- Angular
- TypeScript
- HTML
- CSS

### Testing

- xUnit
- Integration Tests
- Playwright

### Development Tools

- Visual Studio
- Visual Studio Code
- Git
- GitHub
- GitHub Actions
- OpenAI Codex

## 4. Repository Structure

```text
Flexora/
├── backend/
│   ├── src/
│   │   ├── Flexora.API/
│   │   ├── Flexora.Application/
│   │   ├── Flexora.Domain/
│   │   └── Flexora.Infrastructure/
│   └── tests/
├── frontend/
│   └── flexora-web/
├── docs/
├── codex-evidence/
├── scripts/
├── .github/
├── AGENTS.md
├── README.md
└── .gitignore
```

## 5. Architecture Guidelines

Follow a modular monolith architecture using Clean Architecture
principles.

### Domain Layer

- Contains entities, value objects and business rules.
- Remains independent of infrastructure frameworks.
- Must not depend on API or database implementations.

### Application Layer

- Contains application use cases.
- Defines interfaces, DTOs and validation rules.
- Coordinates domain operations.
- Depends on the Domain layer.

### Infrastructure Layer

- Implements persistence and external service integrations.
- Contains EF Core configurations and migrations.
- Implements application interfaces.
- Manages infrastructure-specific concerns.

### API Layer

- Exposes REST endpoints.
- Handles HTTP requests and responses.
- Configures dependency injection.
- Handles authentication and authorization.
- Avoids unnecessary business logic in controllers.

### General Principles

- Prefer simple and maintainable implementations.
- Follow SOLID principles where applicable.
- Avoid unnecessary abstractions.
- Avoid premature optimization.
- Avoid introducing microservices without demonstrated need.
- Keep business modules logically independent.
- Document significant architectural decisions.

## 6. Backend Coding Standards

- Use PascalCase for classes, methods and properties.
- Use camelCase for local variables and parameters.
- Prefix interfaces with I.
- Enable nullable reference types.
- Use asynchronous methods for I/O operations.
- Support CancellationToken where appropriate.
- Use dependency injection.
- Validate incoming requests.
- Use DTOs for API communication.
- Avoid exposing database entities directly.
- Use centralized exception handling.
- Return appropriate HTTP status codes.
- Use structured logging.
- Never silently ignore exceptions.

## 7. Frontend Coding Standards

- Follow Angular standalone component architecture.
- Organize code by business feature.
- Enable strict TypeScript checking.
- Avoid unnecessary use of any.
- Use reactive forms for complex forms.
- Use signals and RxJS where appropriate.
- Separate presentation and data-access responsibilities.
- Build reusable UI components.
- Implement responsive layouts.
- Support keyboard accessibility.
- Handle loading, empty and error states.
- Avoid hardcoded API URLs.
- Never rely exclusively on frontend authorization.

## 8. Database Guidelines

- Use PostgreSQL as the primary database.
- Follow EF Core Code First with migrations.
- Use explicit entity configurations.
- Define appropriate primary and foreign keys.
- Create indexes based on access patterns.
- Use appropriate decimal precision for monetary values.
- Store timestamps consistently in UTC.
- Use transactions for related atomic operations.
- Avoid N+1 query problems.
- Use projections for read-only queries.
- Review generated migrations before applying them.
- Never modify production data without explicit authorization.
- Never commit database credentials.

## 9. Multi-Tenancy Requirements

Tenant isolation is a critical application requirement.

- Tenant-owned data must include tenant identification.
- Resolve tenants using trusted application context.
- Verify authenticated user membership for protected operations.
- Never trust client-provided tenant identifiers alone.
- Enforce tenant isolation on backend operations.
- Apply tenant-scoped queries to business data.
- Prevent cross-tenant file access.
- Scope tenant-specific cache entries appropriately.
- Validate tenant context in background jobs.
- Keep platform-level administration separate.
- Include automated tenant isolation tests.

## 10. Authentication and Security

- Use established authentication frameworks.
- Apply least-privilege authorization.
- Use role-based and policy-based authorization.
- Keep credentials outside source control.
- Use .NET User Secrets for local sensitive configuration.
- Validate uploaded files.
- Restrict file sizes and supported file types.
- Protect sensitive customer information.
- Avoid logging passwords, tokens and personal data.
- Validate input on the server.
- Enforce authorization on protected API endpoints.
- Document significant security decisions.

## 11. Subscription and Feature Management

Flexora follows a modular subscription model.

- Business owners can select individual features.
- Feature pricing must be configurable.
- Calculate subscription totals on the server.
- Never trust client-provided pricing.
- Validate feature dependencies.
- Prevent duplicate feature subscriptions.
- Maintain subscription change history.
- Support upgrades and downgrades.
- Verify active feature entitlements on the backend.
- Preserve existing business data according to retention rules.
- Keep subscription authorization separate from user permissions.
- Clearly distinguish simulated billing from real payments.

Example feature identifiers:

```text
WEBSITE
ADVANCED_ADMIN
EXTENDED_GALLERY
APPOINTMENT_BOOKING
CUSTOMER_MANAGEMENT
STAFF_MANAGEMENT
INVENTORY
ECOMMERCE
ONLINE_PAYMENT
AI_ASSISTANT
```

## 12. Testing Strategy

Maintain automated tests for critical business functionality.

### Unit Tests

- Business rules
- Price calculations
- Feature dependencies
- Subscription lifecycle
- Input validation

### Integration Tests

- API endpoints
- Database operations
- Authentication
- Authorization
- Tenant isolation
- Feature entitlements
- Concurrent booking operations

### End-to-End Tests

- Business onboarding
- User login
- Website configuration
- Subscription customization
- Customer enquiries
- Appointment requests

For every significant feature:

1. Define acceptance criteria.
2. Implement the feature.
3. Add appropriate tests.
4. Run relevant tests when authorized.
5. Review failures.
6. Document actual results.

Never report unexecuted tests as passing.

## 13. Git Workflow

- Maintain meaningful commit history.
- Keep commits focused on individual changes.
- Use descriptive commit messages.
- Avoid committing generated build files.
- Avoid committing credentials and sensitive information.
- Review changes before committing.
- Do not rewrite shared Git history without approval.

Use Conventional Commits.

Examples:

```text
chore: initialize Flexora repository
docs: define business requirements
feat: implement tenant registration
feat: add subscription price calculation
fix: prevent duplicate feature activation
test: add tenant isolation integration tests
refactor: simplify subscription validation
ci: configure automated backend tests
```

## 14. Documentation Requirements

Maintain relevant documentation in the docs directory.

```text
docs/
├── research/
├── requirements/
├── architecture/
├── database/
├── decisions/
├── api/
├── testing/
└── deployment/
```

Document:

- Business problems
- User requirements
- Acceptance criteria
- System architecture
- Database design
- Architectural decisions
- API contracts
- Testing strategies
- Deployment procedures
- Known limitations

## 15. Codex Usage and Evidence

This project participates in the Codex 1-Month Build Challenge.

Maintain authentic development evidence throughout the project.

For significant Codex-assisted tasks, record:

- Date
- Lifecycle stage
- Task objective
- Prompt or prompt summary
- Model used
- Reasoning effort selected
- Reason for model and effort selection
- Implementation approach
- Important decisions
- Changes made
- Verification results
- Relevant Git commit references
- Lessons learned

Do not fabricate development evidence, model names,
reasoning settings, execution results or user feedback.

Redact credentials and private customer information before
publishing evidence.

## 16. Model and Reasoning-Effort Discipline

Select reasoning effort according to task complexity and risk.

| Task | Suggested Effort |
|---|---|
| Formatting and simple documentation | Low |
| Basic UI components | Low |
| Standard CRUD operations | Medium |
| API integration | Medium |
| Database design | High |
| Architecture decisions | High |
| Multi-tenancy | High |
| Authorization design | High |
| Complex debugging | High |
| Critical architectural trade-offs | Extra High, if available |

Use only the models and effort levels actually available.

Record actual selections and explain meaningful deviations
from the suggested approach.

## 17. Development Constraints

- Development budget is zero.
- Prefer free and locally runnable technologies.
- Development hardware has 8 GB RAM.
- Avoid unnecessary resource-intensive services.
- Avoid mandatory paid API dependencies.
- Keep third-party integrations replaceable.
- Support local development without Docker Desktop.
- Prioritize a reliable runnable release.
- Keep the implementation achievable by a solo developer.

## 18. Codex Working Instructions

The developer currently follows a guided, hands-on workflow.

- Explain the objective before suggesting implementation.
- Provide instructions in manageable steps.
- Explain important technical decisions and trade-offs.
- Provide complete file paths when suggesting code changes.
- Identify files that need to be created or modified.
- Explain how to verify each implementation.
- Do not assume that a suggested step has been completed.
- Do not execute commands, modify files or operate the
  developer's computer unless explicitly requested.
- Do not install dependencies without authorization.
- Do not create commits or push code without authorization.
- Do not introduce paid services without authorization.
- Respect the developer's existing work.
- Ask for clarification when requirements are genuinely unclear.

## 19. Definition of Done

A feature is considered complete when:

- Acceptance criteria are satisfied.
- Code follows the project architecture.
- Relevant validation is implemented.
- Authorization and tenant boundaries are respected.
- Loading and error states are handled where applicable.
- Relevant tests pass.
- No credentials are exposed.
- Documentation is updated where necessary.
- Codex evidence is recorded.
- Changes are reviewed and committed.

## 20. Product Philosophy

Start small.
Choose what you need.
Pay for what you use.
Grow at your own pace.

Flexora by AGAM.