# Architecture Decision Records (ADRs)

This directory contains Architecture Decision Records (ADRs) for the Godot C# Dev MCP Server project.

## What is an ADR?

An Architecture Decision Record (ADR) is a document that captures an important architectural decision made along with its context and consequences. ADRs help teams:

- Understand why decisions were made
- Avoid revisiting settled questions
- Onboard new contributors
- Document trade-offs and alternatives considered

## ADR Format

Each ADR follows this structure:

1. **Title**: Short, descriptive name for the decision
2. **Status**: Accepted, Proposed, Deprecated, or Superseded
3. **Date**: When the decision was made
4. **Context**: The problem or situation requiring a decision
5. **Decision**: What was decided
6. **Consequences**: Impact and trade-offs

## ADR Index

| Number | Title | Status | Date |
|--------|-------|--------|------|
| [001](./001-mvp-scope-and-architecture.md) | MVP Scope and Architecture Decisions | Accepted | 2026-01-04 |

## Creating a New ADR

When making a significant architectural decision:

1. Copy the template from an existing ADR
2. Use the next sequential number (e.g., `002-your-decision-title.md`)
3. Fill in all sections with clear, concise information
4. Update this README's index table
5. Commit the ADR with your changes

## References

- [ADR GitHub Organization](https://adr.github.io/)
- [Documenting Architecture Decisions](https://cognitect.com/blog/2011/11/15/documenting-architecture-decisions)
