# Exercise 10 — Prerequisite Knowledge

## Simulated Security Incident Investigation

This document introduces the concepts behind incident response, endpoint telemetry, detection engineering, evidence collection, investigative analysis, and remediation. It builds upon the networking and security concepts introduced in the previous exercises.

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

## 3. Windows Endpoint Telemetry and Sysmon

Windows Event Logs record activity from operating system components and applications. Microsoft Sysmon is an additional monitoring service that records detailed system activity in the `Microsoft-Windows-Sysmon/Operational` event log. Sysmon provides telemetry; it is not an antivirus or an endpoint isolation tool.

| Event ID | Event type | Investigative value |
| --- | --- | --- |
| 1 | Process creation | Executable path, command line, parent process, user and configured hashes |
| 3 | Network connection | Process associated with a connection, protocol, addresses and ports |
| 11 | File creation | File creation or overwrite associated with a process |
| 12 | Registry object creation or deletion | Changes to registry keys and objects |
| 13 | Registry value set | Registry value modifications |
| 22 | DNS query | Domain lookup activity associated with a process |

Event availability depends on the Sysmon configuration and log retention. A missing event does not necessarily establish that an action never occurred. Broad collection can generate substantial log volume, causing older records to be overwritten.

### Process relationships

A parent process can launch a child process. Investigators examine the executable path, command line, user context and parent-child relationship to understand why a process ran. A process ID (PID) can be reused; Sysmon's ProcessGuid provides a more reliable way to associate events with a particular process instance on an endpoint.

### Registry activity

The Windows Registry stores operating system and application configuration. Some registry locations can cause programs to execute automatically, but not every registry modification represents persistence. The simulator writes non-executing markers under the current user's registry hive (HKCU). These markers demonstrate observable registry activity without configuring automatic execution.

## 4. Detection Engineering

Detection engineering involves translating observable behavior into detection logic, testing that logic and evaluating its limitations. A Suricata signature can match protocol attributes and application-layer content, such as an HTTP request URI. A signature identifier (SID) distinguishes a rule, while its revision identifies a version of that rule.

An IDS alert indicates a rule match, not necessarily a successful attack. In IDS-only mode, Suricata observes and alerts rather than enforcing a block. Firewall policy decisions must be evaluated separately. A signature designed around a fixed training URI is useful for demonstrating detection and correlation, but is not a general-purpose malware detector.

## 5. Cross-Source Event Correlation

Endpoint, firewall, IDS and application logs provide different perspectives on the same activity. Sysmon can associate a connection with an executable; a firewall records policy decisions; Suricata identifies matching traffic; and an HTTP server records requests it receives.

A network five-tuple consists of source IP address, destination IP address, source port, destination port and transport protocol. Matching these fields within a relevant time window strengthens correlation. NAT can change addresses or ports, so investigators must account for translation when comparing observations across interfaces. Application logs may omit some fields, limiting the strength of a match.

Use UTC and a common time reference where possible. Synchronization does not guarantee identical timestamps: clock offsets, event generation and collection delays can remain. Correlate multiple attributes rather than relying on timestamps alone.

## 6. Digital Evidence

Digital evidence is information that can support or refute an investigative conclusion.

| Evidence source | Potential investigative value |
| --- | --- |
| Firewall logs | Connection attempts and policy decisions |
| IDS alerts | Traffic matching detection criteria |
| Authentication logs | Login attempts, identities, and outcomes |
| Packet captures | Protocol behavior and observable traffic content |
| Windows Event Logs and Sysmon | Process execution, file and registry activity, DNS queries, and network connections |
| Application logs | Requests received and application-level outcomes |
| Live process and connection information | Running activity and active network sessions |
| File metadata and hashes | Artifact identification and integrity comparison |

Evidence sources have different visibility and limitations. For example, a firewall pass log does not establish that an application accepted a connection.

## 7. Evidence Preservation

Investigative actions can alter the system being examined. Restarting a system, terminating a process, or deleting a file may destroy useful evidence.

Volatile evidence, such as memory contents and active connections, may disappear when a system shuts down. Persistent evidence, such as stored logs and files, may remain but can still be modified or deleted.

Preserve relevant evidence where feasible, document collection methods and times, and restrict access to collected material. Cryptographic hashes can help verify that a collected file has not changed since hashing; they do not prove that its original contents were accurate.

Chain of custody documents who collected, handled, transferred, or accessed evidence. The required rigor depends on organizational, legal, and investigative requirements.

## 8. Indicators of Compromise and Attack Behavior

An Indicator of Compromise (IOC) is an observable artifact associated with a potential or known compromise. Examples include suspicious file hashes, domains, IP addresses, or file paths.

Behavioral indicators describe potentially suspicious activity, such as unusual authentication patterns or unexpected process execution. They may be useful even when a specific known IOC is absent.

Indicators require context. An IP address may be shared, a legitimate tool may be misused, and a suspicious filename may be benign. A match is a starting point for investigation, not automatic proof of compromise. In a controlled simulation, these artifacts are training indicators rather than evidence of an actual compromise.

## 9. Investigative Analysis and Scoping

An investigation should establish what happened, which systems or accounts were affected, and what remains unknown.

| Question | Example evidence |
| --- | --- |
| Where did activity originate? | Source addresses, session records |
| What was targeted? | Destination addresses, ports, accounts |
| Was access obtained? | Successful authentication and endpoint activity |
| What occurred afterward? | Process, file, and network activity |
| Did activity spread? | Related events on additional hosts |

Distinguish observations from inferences. A hypothesis should be tested against evidence, including evidence that contradicts it. An unverified assumption should not be presented as a confirmed finding.

## 10. Timeline Reconstruction

A timeline organizes relevant observations chronologically to help establish relationships between events.

The following is a hypothetical example, not a record of the exercise results:

| Time (UTC) | Source | Observation |
| --- | --- | --- |
| 14:00:00 | Firewall | TCP connection to Ubuntu port 22 permitted |
| 14:00:03 | Ubuntu | Failed SSH authentication |
| 14:00:10 | Ubuntu | Additional failed authentication |
| 14:00:20 | Ubuntu | Successful SSH authentication |

The sequence warrants further investigation, but a successful login following failures does not independently prove unauthorized access. Compare source addresses, accounts, session identifiers, and subsequent activity. Apply the time synchronization and correlation principles described in Section 5.

## 11. MITRE ATT&CK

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

## 12. Containment, Eradication, and Recovery

Containment limits the immediate impact of an incident. Examples include isolating an affected host, restricting network access, or disabling a compromised account.

Eradication addresses malicious artifacts and underlying causes, such as compromised credentials or insecure configurations. Recovery restores normal operations and verifies that necessary services function securely.

The appropriate response depends on confidence in the findings, operational impact, evidence preservation requirements, and authorization. Blocking communication with a specific destination may interrupt activity without isolating the endpoint or resolving the underlying compromise. Preserve relevant evidence before removing artifacts when operational circumstances permit.

## 13. Incident Documentation and Lessons Learned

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
[prerequisite-knowledge (14).md](https://github.com/user-attachments/files/36659056/prerequisite-knowledge.14.md)
