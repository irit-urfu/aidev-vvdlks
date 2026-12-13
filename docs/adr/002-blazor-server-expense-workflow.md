# ADR-002: Blazor Server UI for the expense workflow

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related requirements:** `ФТ-03`, `ФТ-06`–`ФТ-09`, `БП-1`–`БП-3`, `БП-5`
- **Related documents:** `docs/architecture.md`, `docs/api.md`, `docs/data-model.md`, `docs/testing.md`
- **Approval:** The user approved a minimal UI and selected Blazor Web App with Interactive Server rendering on 2026-12-06.

## Context

The repository currently contains a .NET domain library and xUnit tests, but no web host or UI project. The selected T-003 epic includes the expense form workflow: validating expense input, calculating and confirming shares, adding a participant inline without losing draft values, and saving the participant and expense only after confirmation. The product describes the application as a responsive SPA and specifies the expense form as screen Э-03.

The domain library alone cannot demonstrate that form values remain available after an inline participant validation error. Adding a UI host is therefore a real architectural choice required to verify the complete selected scenario. Persistence, external services, and a public REST API are not required for this epic.

## Options considered

1. **Blazor Web App with Interactive Server rendering on .NET 8 — selected.**
   - Reuses the existing C# domain library and .NET toolchain.
   - Supports interactive form state and inline participant entry without a separate REST API.
   - Requires an ASP.NET Core host and SignalR circuit; application state is volatile.
2. **ASP.NET Core Razor Pages.**
   - Uses the same server-side .NET stack and avoids a separate REST API.
   - Full-page form posts add complexity to retaining and validating the in-progress expense form for inline participant entry.
3. **Blazor WebAssembly with a separate API.**
   - Provides a client-side SPA, but requires an HTTP API and hosting arrangement not needed to validate this epic.
4. **Keep the domain library only.**
   - Preserves the existing architecture, but cannot demonstrate the form-state behavior in `ФТ-03` or the end-to-end expense-entry scenario.

## Decision

Add a minimal Blazor Web App targeting .NET 8 with Interactive Server rendering for the T-003 expense workflow. The UI calls the existing domain library directly; no separate REST API is introduced. Trip state is held in an in-memory scoped workspace for the active Blazor circuit. No database or external integration is added.

The expense form owns its unsaved draft values. Inline participant validation must not clear those values. A newly entered participant is temporary form data until the user confirms a valid expense save; the domain operation then adds the participant and the expense with its selected share as one state transition. A failed save must leave the saved trip unchanged.

This decision is limited to the minimum workflow needed for T-003. It does not establish a general web API, persistence strategy, authentication model, or UI framework for other screens.

## Consequences

### Positive

- The selected epic has a runnable user workflow rather than only a domain-level capability.
- Existing domain rules remain in the domain library and are testable independently.
- Interactive form state can be checked directly for inline-add and validation behavior.

### Negative and constraints

- Trip and expense state is lost when the server process or active circuit ends; durable storage is outside this epic.
- The solution gains an ASP.NET Core host and SignalR-based interaction.
- The UI is not a production-ready multi-user or persistent application.

## Verification

- The Release solution build and all unit tests pass with zero warnings.
- The expense form supports equal and manual shares, validates invalid input, and retains entered values after an inline participant validation error.
- A participant entered inline is persisted with the expense only after successful confirmation; failed validation leaves the saved trip unchanged.
- The expense workflow is checked at the target mobile viewport and at widths from 320 px to 430 px for horizontal overflow and required touch-target sizes.
