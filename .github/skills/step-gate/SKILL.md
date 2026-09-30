---
name: step-gate
description: Use this skill to command Copilot to execute a specific phase while enforcing boundaries and stopping when done.
---

Act as a Principal Engineer. Read instructionPortfolio.md. 

CURRENT TASK: Execute [Phase 3 Step 1 (Home)].

RULES:
1. Implement only the components, CSS, and minimal project configurations needed for this step.
2. Do NOT generate code for Step 2 (Projects), Step 3 (Blog), or subsequent steps.
3. Provide the complete code for modified/created files.
4. Generate the corresponding learning guide at docs/learning/phase-3-step-1-home.md.
5. Once done, provide a Verification Report with dotnet build / dotnet run instructions, then HALT with:
   "Phase 3 Step 1 (Home) is complete and verified. Awaiting your explicit command to proceed to Phase 3 Step 2 (Projects)."