# Exercise 10 — Incident Investigation Report

**Network Security Project | Analyst report template**

Use this document to record the results of your own investigation after completing the [Exercise 10 walkthrough](10-walkthrough.md). The report is an analyst deliverable, not an additional walkthrough or answer key. Replace bracketed prompts and blank table entries with your observations. Add rows or findings as needed.

This is an authorized simulation in an isolated training environment. Distinguish simulated suspicious activity from actual compromise. Do not invent evidence, impact, attribution, or response outcomes. Use **Not observed**, **Not assessed**, **Unknown**, or **Not applicable** where appropriate, with a brief explanation. Retain original evidence separately; review and sanitize any copies intended for public distribution.

## 1. Incident Overview

| Field | Analyst entry |
| --- | --- |
| Incident reference / case ID | |
| Incident title | |
| Analyst | |
| Report version | |
| Report date (UTC) | |
| First observed activity (UTC) | |
| Initial detection time (UTC) | |
| Detection source / reporting method | |
| Incident category | |
| Priority / severity | |
| Current status | |
| Investigation run or time window | |
| Resolution or closure time (UTC), if applicable | |

**Severity rationale:** [Justify the assigned priority using the observed scope, actual or potential impact, and urgency. Distinguish lab impact from hypothetical real-world consequences.]

**Incident disposition:** [State whether the investigation confirmed simulated suspicious activity, ruled out a concern, or remains inconclusive.]

## 2. Executive Summary

[Summarize in one or two paragraphs what prompted the investigation, what was established, which systems were involved, what impact was identified, and what response was taken. State the final disposition and any important outstanding uncertainty. Use language understandable to a non-technical reader.]

## 3. Scope and Impact

### 3.1 Investigation Scope

[Define the systems, network segments, accounts, time window and data sources included in the investigation. Explain what was excluded. Distinguish systems showing relevant activity from systems that merely provided telemetry or were checked as a precaution.]

| System / asset | Hostname or IP address | Role / function | Observed involvement | Evidence reference |
| --- | --- | --- | --- | --- |
| | | | | |
| | | | | |
| | | | | |

**Involved account(s), if identified:** [Record observed accounts and their relationship to the activity.]

**Scope limitations:** [Describe unexamined systems, unavailable records or restricted collection.]

### 3.2 Impact Assessment

| Impact area | Observed impact | Evidence / rationale |
| --- | --- | --- |
| Confidentiality — unauthorized disclosure or access to data | | |
| Integrity — unauthorized or unexpected modifications | | |
| Availability — disruption to systems or services | | |
| Operational impact | | |

**Potential impact in a real incident:** [Describe plausible consequences separately from effects actually observed in this simulation.]

## 4. Evidence Collection and Preservation

Record what you collected, how it was obtained, who collected it, and where the original is retained. Assign each item a unique evidence ID (for example, E-01) and refer to that ID throughout the report.

| Evidence ID | Source / system | Artifact and collection method | Collected at (UTC) / by | Storage location / file reference |
| --- | --- | --- | --- | --- |
| | | | | |
| | | | | |
| | | | | |
| | | | | |

For each available source, identify the relevant record locator (event record ID, log timestamp, alert or signature ID, file path, or equivalent). Where practical, retain raw logs or exports as well as screenshots. If a file was exported or acquired, record its SHA-256 hash when calculated; distinguish the hash of collected evidence from the hash of an investigated executable.

| Evidence ID | SHA-256 (if calculated) | Integrity verification / handling notes |
| --- | --- | --- |
| | | |
| | | |

**Time reference and clock accuracy:** [Record the time zone of each source, normalization to UTC, synchronization checks, and any observed clock offset or timestamp uncertainty.]

**Preservation limitations:** [Describe evidence that was not collected, overwritten, or otherwise unavailable. Do not assert that an artifact was preserved or verified unless you actually did so.]

### Optional — Evidence Custody Record

Use this table if evidence is transferred or handled by another person. Mark it Not applicable if no transfer occurred.

| Evidence ID | Date / time (UTC) | Released by | Received by | Reason / handling or integrity check |
| --- | --- | --- | --- | --- |
| | | | | |

## 5. Incident Timeline

Reconstruct the sequence using recorded timestamps and evidence references. Clearly distinguish an event's occurrence time from its detection or collection time. If you performed more than one simulation run, keep each run identifiable and do not combine unrelated events into one sequence. Document discrepancies rather than silently changing original timestamps.

| Date and time (UTC) | Run / source | Event or response action | Evidence reference | Notes / uncertainty |
| --- | --- | --- | --- | --- |
| | | | | |
| | | | | |
| | | | | |
| | | | | |
| | | | | |
| | | | | |

## 6. Technical Investigation

### 6.1 Initial Detection and Triage

- **Initial observation:** [What triggered investigation? Record the alert, event, report or other observation.]
- **Validation:** [How did you determine whether the observation was relevant?]
- **Initial hypothesis:** [What did you think was occurring before further analysis? Consider alternative explanations.]

### 6.2 Endpoint Analysis

Document findings from the endpoint evidence. Include relevant event identifiers and associated process, user or artifact details when available. A single event does not necessarily establish malicious intent.

| Analysis area | Observed details | Evidence reference | Interpretation / confidence |
| --- | --- | --- | --- |
| Process execution and parent-child relationships | | | |
| File activity and artifact metadata | | | |
| Registry or configuration changes | | | |
| Endpoint network activity | | | |
| Other relevant activity, if any | | | |

### 6.3 Network and Application Analysis

| Analysis area | Observed details | Evidence reference | Interpretation / confidence |
| --- | --- | --- | --- |
| Firewall policy decisions and associated traffic | | | |
| IDS detection and relevant signature details | | | |
| Centralized log collection and forwarding | | | |
| Application or service logs | | | |

### 6.4 Event Correlation and Findings

[Explain how independent endpoint, network and application records support or contradict your findings. Identify which process identifiers, network connection details, timestamps or other fields establish relationships. Explain any conflicting evidence.]

| Finding ID | Evidence-supported conclusion | Supporting evidence IDs | Confidence / rationale |
| --- | --- | --- | --- |
| | | | |
| | | | |

**Origin / root cause:** [Describe the initiating activity or condition supported by the evidence; distinguish the cause of the training activity from a security vulnerability. If an initial access method or root cause cannot be established, say so.]

**Unresolved questions and alternative explanations:** [Identify what remains uncertain and what further evidence would increase confidence.]

### 6.5 Simulated Indicators

Record relevant artifacts and observed activity patterns that could support future identification of the simulated behavior. Treat them as contextual training indicators, not automatically malicious values.

| Indicator type | Observed value | Context / significance | Evidence reference |
| --- | --- | --- | --- |
| | | | |
| | | | |
| | | | |
| | | | |

## 7. Incident Response and Recovery

Document decisions and actions actually taken. Include the rationale, time, outcome and associated evidence. Distinguish the scope of each action from wider containment or remediation that was not performed.

### 7.1 Containment

**Objective and rationale:** [Describe the response decision, the behavior it was intended to limit, and why the action was proportionate.]

| Action | Date / time (UTC) | Result and verification | Evidence reference |
| --- | --- | --- | --- |
| | | | |
| | | | |

**Remaining exposure or limitations:** [Explain what the selected containment action did not address.]

### 7.2 Eradication and Recovery

| Phase | Action performed | Date / time (UTC) | Result / validation | Evidence reference |
| --- | --- | --- | --- | --- |
| Eradication | | | | |
| Recovery | | | | |
| Recovery | | | | |

[Describe how you determined whether the exercise-specific artifacts were removed, temporary changes were restored, and required controls and services remained operational. Identify any components retained intentionally.]

### 7.3 Validation of Response Effectiveness

Record both the expected and observed results of checks. A failed connection alone does not necessarily establish the cause of the failure; use supporting evidence to confirm enforcement when available.

| Test / control objective | Expected result | Actual result | Pass / Fail / Not tested | Evidence reference |
| --- | --- | --- | --- | --- |
| Targeted containment effectiveness | | | | |
| Artifact remediation | | | | |
| Intended baseline connectivity | | | | |
| Security controls and telemetry | | | | |
| Lab isolation / restored configuration | | | | |

**Residual risk and outstanding work:** [Identify any failed tests, unresolved risks, or follow-up verification needed.]

### Optional — Communication Record

For a real organization, record applicable notifications, escalation and decision-makers. Exercise 10 does not require contacting outside agencies or organizations. If working individually, mark this section Not applicable.

| Date / time (UTC) | Recipient or role | Update / decision | Follow-up action |
| --- | --- | --- | --- |
| | | | |

## 8. Lessons Learned and Recommendations

Evaluate the effectiveness of detection and response, the quality of available evidence, what worked well, and what could be improved. Make recommendations specific to the observed limitations instead of proposing unrelated controls.

- **What worked well:** [Describe effective controls and investigative methods.]
- **What could be improved:** [Describe shortcomings in visibility, retention, correlation, response or documentation.]
- **Additional investigation or testing:** [Record any follow-up work that would resolve uncertainty.]

| Recommendation | Related finding / rationale | Priority | Proposed owner / role | Target date / status |
| --- | --- | --- | --- | --- |
| | | | | |
| | | | | |

## 9. Conclusion and Case Closure

[State the final assessment, whether the case met its closure criteria, and why. Identify unresolved findings and limitations; do not declare a real incident resolved or a system uncompromised solely on the basis of bounded lab evidence.]

- [ ] Investigation scope and conclusions are documented.
- [ ] Findings are traceable to retained evidence or identified limitations.
- [ ] Simulated indicators and timeline are documented.
- [ ] Response actions and their observed effectiveness are documented.
- [ ] Recovery checks and outstanding risks are recorded.
- [ ] Lessons learned and follow-up actions are identified.
- [ ] Evidence and report are reviewed for sensitive information before sharing.

**Final status:** [Open / Closed / Follow-up required]

**Analyst sign-off:** [Name or initials]

**Closure / review date (UTC):** [Date or Not applicable]

## Appendix — Supporting Evidence

[Link to your own sanitized screenshots, log excerpts, exports or supplementary diagrams. Keep evidence identifiers consistent with the register. Do not include credentials, personal information or sensitive records in a public repository; retain any original evidence separately.]

## Template References

This independently authored training template is adapted in scope and structure from the following published incident response resources. It is not an official form, a compliance checklist, or a substitute for an organization's own incident reporting process.

- **NIST — [SP 800-61 Rev. 3: Incident Response Recommendations and Considerations for Cybersecurity Risk Management](https://csrc.nist.gov/pubs/sp/800/61/r3/final)** (April 2025). Informed the analysis, evidence integrity and provenance, incident management, recovery verification and after-action documentation sections (particularly RS.MA, RS.AN and RC.RP).
- **CISA — [Federal Government Cybersecurity Incident and Vulnerability Response Playbooks](https://www.cisa.gov/sites/default/files/2024-08/Federal_Government_Cybersecurity_Incident_and_Vulnerability_Response_Playbooks_508C.pdf)**, Incident Response Playbook and Appendix B. Informed the scope, evidence collection, action tracking and response validation structure. Adapted to an individual lab exercise rather than federal reporting requirements.
- **SANS Institute — [Cyber Security Incident Response Incident Summary](https://assets.contentstack.io/v3/assets/blt36c2e63521272fdc/bltf6950592a5392389/6372b91fe72c60105ee2669a/CFIHF_Incident_Response_Identification.pdf)** (2022) and [Computer Security Incident Handling Forms: Incident Identification](https://www.sans.org/media/score/incident-forms/IH-Identification.pdf). Informed the initial incident identification and reporting metadata.
- **Australian Signals Directorate / Australian Cyber Security Centre — [Cyber Security Incident Response Planning: Practitioner Guidance](https://www.cyber.gov.au/publication/cyber-security-incident-response-planning-practitioner-guidance)**, post-incident review analysis template and action register. Informed the executive summary, impact, chronology, lessons learned and improvement tracking.

---

Return to the [Exercise 10 overview](README.md) or [walkthrough](10-walkthrough.md).
[incident-investigation-report (1).md](https://github.com/user-attachments/files/36661350/incident-investigation-report.1.md)
