
# .NET Engineering Standards

This document is a baseline reference for AI-assisted .NET engineering workflows.
Adapt it to the team's approved architecture, security policies, and repository conventions.

## 1. General principles
- Prefer clear, simple, maintainable solutions over unnecessary abstraction.
- Follow SOLID principles where they improve design; do not apply patterns mechanically.
- Keep business logic separate from transport, persistence, and infrastructure concerns.
- Make assumptions explicit and keep changes focused.

## 2. C# and .NET
- Use nullable reference types and address compiler warnings rather than suppressing them without justification.
- Use `async`/`await` for genuinely asynchronous I/O.
- Pass `CancellationToken` through asynchronous call chains where appropriate.
- Dispose disposable resources correctly; prefer `using` or `await using`.
- Avoid blocking asynchronous work with `.Result` or `.Wait()`.
- Use dependency injection for application dependencies and choose service lifetimes deliberately.
- Avoid static mutable state unless there is a clear, safe reason.

## 3. API design
- Validate untrusted input at system boundaries.
- Use consistent HTTP status codes and structured error responses.
- Keep API contracts explicit and document breaking changes.
- Apply authentication and authorisation at the appropriate boundary.
- Do not expose internal exception details to clients.

## 4. Data access
- Use parameterised queries; never concatenate untrusted input into SQL.
- Be deliberate about transaction boundaries and consistency.
- Avoid N+1 query patterns and unnecessary data loading.
- Apply pagination to potentially large result sets.
- Treat schema changes as deployable changes; consider migration and rollback strategy.
- Do not log credentials, tokens, personal data, or sensitive business data.

## 5. Resilience and reliability
- Set sensible timeouts for outbound calls.
- Use retries only for transient failures and only when operations are safe to retry.
- Use exponential backoff and jitter where appropriate.
- Avoid retry storms; consider circuit breakers and bulkheads for critical dependencies.
- Make operations idempotent where practical.
- Handle partial failures and dependency unavailability explicitly.

## 6. Security
- Follow least privilege for identities, permissions, and service access.
- Store secrets in an approved secret manager; do not commit them to source control.
- Use secure transport and validate certificates.
- Validate and encode data appropriately for its destination.
- Keep dependencies patched and review security advisories.
- Avoid leaking sensitive information through logs, exceptions, telemetry, or API responses.

## 7. Logging and observability
- Use structured logging with stable event names and useful properties.
- Include correlation or trace identifiers across service boundaries.
- Log meaningful state transitions and failures; avoid noisy logs.
- Use appropriate log levels: Trace/Debug for diagnostics, Information for normal milestones, Warning for recoverable unexpected conditions, and Error for failed operations.
- Never log secrets, access tokens, passwords, or sensitive payloads.
- Ensure logs, metrics, and traces support diagnosis without excessive cardinality or cost.

## 8. Testing
- Unit-test business rules and edge cases.
- Integration-test persistence, messaging, and external boundaries where practical.
- Test validation, authorisation, error handling, cancellation, and retry behaviour.
- Keep tests deterministic and independent.
- Do not use production data or real production credentials in tests.

## 9. Code review expectations
- Findings should be actionable, evidence-based, and prioritised by severity.
- Distinguish confirmed defects from potential risks.
- Include tests or verification steps for non-obvious findings.
- Avoid style-only feedback unless it materially affects readability or consistency.

## 10. Project-specific overrides
The repository's explicit conventions, architecture decision records, and approved security policies take precedence over this baseline. If a conflict is found, identify it rather than silently choosing one.
