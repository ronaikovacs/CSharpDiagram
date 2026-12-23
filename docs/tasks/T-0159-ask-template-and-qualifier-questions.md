---
id: T-0159
type: spike
phase: 22-templates-and-qualifiers
module: none
status: review
priority: high
depends-on: [T-0158]
---

# T-0159: Ask the template and qualifier questions

## Description

The first task of phase 22, requested by the user on 2026-12-22: when the phase starts, put the open questions to the user before anything is planned in detail or built.

The questions are Q1–Q8 in [22-templates-and-qualifiers-options.md](../plan/22-templates-and-qualifiers-options.md), each with options, a picture and a recommendation. Q9 (when) is answered: a phase of its own.

1. Check that the paper still matches the code.
2. Ask the questions in the chat, with the pictures: templates (Q1–Q4), then qualifiers (Q5–Q8). Don't assume the recommendations, also not in night mode.
3. Record the answers, plan the spec changes and create the tasks.

## Acceptance criteria

- [x] The user has answered Q1–Q8.
- [x] The decisions are recorded (ADR where needed), with the changes planned for csd-syntax and diagram-contract.
- [ ] The implementation tasks exist and the user has approved the list.
