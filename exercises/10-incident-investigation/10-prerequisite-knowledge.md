# Exercise 10 — Prerequisite Knowledge

## Simulated Security Incident Investigation

This document introduces the concepts behind incident response, evidence collection, investigative analysis, and remediation.

## 1. Security Events, Alerts, and Incidents

| Term | Description |
| --- | --- |
| Event | An observable occurrence within a system or network. |
| Alert | A notification that activity met defined detection criteria. |
| Security incident | An occurrence that jeopardizes, or imminently threatens, information security or violates applicable security policy. |

A failed login is an event. Repeated failed logins may trigger an alert. Whether the activity constitutes an incident depends on the evidence, context, and applicable incident criteria.

## 2. Incident Response Lifecycle

Incident response is an organized approach to identifying, managing, and recovering from security incidents. A commonly taught lifecycle consists of the following activities:

| Phase | Purpose |
| --- | --- |
| Preparation | Establish tools, procedures, responsibilities, and visibility. |
| Detection and analysis | Identify suspicious activity, validate findings, and assess scope. |
| Containment | Limit ongoing harm and prevent further spread. |
| Eradication | Remove malicious artifacts and address causes of compromise. |
| Recovery | Restore normal operations and validate security. |
| Post-incident activity | Document lessons learned and improve controls. |

These activities can overlap and repeat. This is a traditional teaching model, not a verbatim representation of the current NIST incident response framework.

## 3. Digital Evidence

Digital evidence is information that can support or refute an investigative conclusion.

| Evidence source | Potential investigative value |
| --- | --- |
| Firewall logs | Connection attempts and policy decisions |
| IDS alerts | Traffic matching detection criteria |
| Authentication logs | Login attempts, identities, and outcomes |
| Packet captures | Protocol behavior and observable traffic content |
| Process and connection information | Running activity and active network sessions |
| File metadata and hashes | Artifact identification and integrity comparison |

Evidence sources have different visibility and limitations. For example, a firewall pass log does not establish that an application accepted a connection.

## 4. Evidence Preservation

Investigative actions can alter the system being examined. Restarting a system, terminating a process, or deleting a file may destroy useful evidence.

Volatile evidence, such as memory contents and active connections, may disappear when a system shuts down. Persistent evidence, such as stored logs and files, may remain but can still be modified or deleted.

Preserve relevant evidence where feasible, document collection methods and times, and restrict access to collected material. Cryptographic hashes can help verify that a collected file has not changed since hashing; they do not prove that its original contents were accurate.

Chain of custody documents who collected, handled, transferred, or accessed evidence. The required rigor depends on organizational, legal, and investigative requirements.

## 5. Indicators of Compromise and Attack Behavior

An Indicator of Compromise (IOC) is an observable artifact associated with a potential or known compromise. Examples include suspicious file hashes, domains, IP addresses, or file paths.

Behavioral indicators describe potentially suspicious activity, such as unusual authentication patterns or unexpected process execution. They may be useful even when a specific known IOC is absent.

Indicators require context. An IP address may be shared, a legitimate tool may be misused, and a suspicious filename may be benign. A match is a starting point for investigation, not automatic proof of compromise.

## 6. Investigative Analysis and Scoping

An investigation should establish what happened, which systems or accounts were affected, and what remains unknown.

| Question | Example evidence |
| --- | --- |
| Where did activity originate? | Source addresses, session records |
| What was targeted? | Destination addresses, ports, accounts |
| Was access obtained? | Successful authentication and endpoint activity |
| What occurred afterward? | Process, file, and network activity |
| Did activity spread? | Related events on additional hosts |

Distinguish observations from inferences. A hypothesis should be tested against evidence, including evidence that contradicts it. An unverified assumption should not be presented as a confirmed finding.

## 7. Timeline Reconstruction

A timeline organizes relevant observations chronologically to help establish relationships between events.

The following is a hypothetical example, not a record of the exercise results:

| Time (UTC) | Source | Observation |
| --- | --- | --- |
| 14:00:00 | Firewall | TCP connection to Ubuntu port 22 permitted |
| 14:00:03 | Ubuntu | Failed SSH authentication |
| 14:00:10 | Ubuntu | Additional failed authentication |
| 14:00:20 | Ubuntu | Successful SSH authentication |

The sequence warrants further investigation, but a successful login following failures does not independently prove unauthorized access. Compare source addresses, accounts, session identifiers, and subsequent activity. Account for clock drift and collection delays.

## 8. MITRE ATT&CK

MITRE ATT&CK is a knowledge base of adversary tactics and techniques based on observed behavior. It provides a common vocabulary for describing activity and mapping detection coverage.

| Term | Meaning |
| --- | --- |
| Tactic | The objective behind an adversary's behavior. |
| Technique | A method used to achieve an objective. |
| Sub-technique | A more specific form of a technique. |
| Procedure | A specific implementation of a technique in practice. |

| Example behavior | Potential ATT&CK mapping |
| --- | --- |
| Network service discovery | T1046 — Network Service Discovery |
| Repeated password guessing | T1110.001 — Password Guessing |
| Adversarial use of legitimate credentials | T1078 — Valid Accounts |

These mappings describe behavior when supported by evidence. Routine administration or authorized testing can resemble adversary techniques. A mapping does not prove malicious intent or identify an attacker.

Reference: [MITRE ATT&CK](https://attack.mitre.org/)

## 9. Containment, Eradication, and Recovery

Containment limits the immediate impact of an incident. Examples include isolating an affected host, restricting network access, or disabling a compromised account.

Eradication addresses malicious artifacts and underlying causes, such as compromised credentials or insecure configurations. Recovery restores normal operations and verifies that necessary services function securely.

The appropriate response depends on confidence in the findings, operational impact, evidence preservation requirements, and authorization. Blocking an IP address may interrupt activity without resolving the underlying compromise.

## 10. Incident Documentation and Lessons Learned

An incident report should communicate the findings in a manner that supports decision-making and future improvements.

| Report component | Purpose |
| --- | --- |
| Executive summary | Summarizes the incident, impact, and status. |
| Scope and timeline | Identifies affected resources and relevant events. |
| Evidence and findings | Documents observations and supported conclusions. |
| Response actions | Records actions taken and their outcomes. |
| Recommendations | Identifies improvements and remaining risks. |
| Limitations | Records missing evidence, uncertainty, and unresolved questions. |

The objective is not to force every observation into a predetermined attack narrative. A well-supported conclusion that activity was benign, unsuccessful, or inconclusive is also a valid investigative outcome.

---

Return to the [Exercise 10 README](README.md) or continue to the [walkthrough](10-walkthrough.md).
