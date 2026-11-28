# Exercise 08 — Prerequisite Knowledge

## Centralized Syslog & Event Correlation

This document introduces the concepts behind security logging, centralized collection, and the correlation of events across multiple systems.

## 1. Security Telemetry

Telemetry is information collected from systems, applications, and network devices about their activity and condition. Logs are one form of telemetry; packet captures, metrics, and network flow records are others.

| Log source | Examples of recorded activity |
| --- | --- |
| Firewall | Allowed and blocked connections |
| Authentication service | Successful and failed login attempts |
| IDS | Traffic matching detection signatures |
| Web server | HTTP requests and response status codes |
| Operating system | Service activity, errors, and system changes |

An event is an observed occurrence. An alert is a notification generated when activity meets detection criteria. Neither necessarily indicates a security incident.

## 2. Centralized Logging

Centralized logging collects records from multiple systems at a common destination. This makes it easier to search activity across systems, preserve records independently of their original source, and investigate related events.

```text
Firewall ---------+
Linux server -----+--> Central log collector --> Search and analysis
IDS --------------+
```

A collector receives and stores records. A forwarder sends records from a source to another system. Depending on the architecture, a relay may receive and forward records without being their final storage location.

Centralized logging does not guarantee that every event is collected. Source configuration, connectivity, storage capacity, and retention policies all affect visibility.

## 3. Syslog

Syslog is a standard for communicating event messages. Implementations such as rsyslog and syslog-ng can receive, process, store, and forward messages. RFC 5424 defines a standardized message format; older implementations may use the legacy format described in RFC 3164.

| Transport | Common port | Characteristics |
| --- | --- | --- |
| UDP | 514 | Connectionless; delivery is not guaranteed. |
| TCP | 514 (common deployment convention) | Reliable byte-stream transport; does not itself guarantee persistent storage. |
| TLS over TCP | 6514 | Provides encrypted transport and supports peer authentication when properly configured. |

Ports are configurable. Plain UDP and TCP syslog do not inherently encrypt messages or authenticate their sender.

## 4. Syslog Message Structure

A simplified example of an RFC 5424 message:

```text
<38>1 2026-11-25T15:30:00Z ubuntu sshd 1539 - - Failed password for ubuntu from 172.16.77.11 port 55428 ssh2
```

| Field | Meaning |
| --- | --- |
| `<38>` | Priority value (PRI), encoding facility and severity |
| `1` | Syslog format version |
| Timestamp | Time reported by the source |
| `ubuntu` | Reported hostname |
| `sshd` | Application name |
| `1539` | Process identifier |
| `- -` | Unspecified message ID and structured data |
| Remaining text | Event message |

The facility identifies a category of message source. The severity describes the importance assigned by the logging application. Priority is calculated as `(facility × 8) + severity`. In this example, facility 4 (security/authorization) and severity 6 (informational) produce priority 38.

| Severity | Level |
| --- | --- |
| 0 | Emergency |
| 1 | Alert |
| 2 | Critical |
| 3 | Error |
| 4 | Warning |
| 5 | Notice |
| 6 | Informational |
| 7 | Debug |

Syslog severity is not the same as incident severity. An informational authentication event may be important to an investigation.

## 5. Parsing and Normalization

Parsing extracts meaningful fields from a log message. Normalization represents comparable fields consistently across different log sources.

| Original field | Normalized field |
| --- | --- |
| `SRC` (firewall) | Source IP |
| `src_ip` (IDS) | Source IP |
| `DPT` (firewall) | Destination port |
| `dest_port` (IDS) | Destination port |

Normalization makes searching and correlation easier, but original records should be retained where practical. Parsing errors and incorrect field mappings can lead to misleading conclusions.

## 6. Timestamps and Time Synchronization

Reliable timestamps are essential when reconstructing activity across systems. Network Time Protocol (NTP) is commonly used to synchronize system clocks.

Event time is when the source reports an occurrence. Ingestion time is when the collector receives it. Differences can result from clock drift, time zones, buffering, or transmission delays.

UTC provides a consistent reference for comparison. Converting timestamps to UTC does not correct an inaccurate source clock. When clocks differ, correlate using additional fields rather than relying on timestamps alone.

## 7. Event Correlation

Event correlation associates records using shared attributes, timing, and context to identify relationships that may not be apparent from individual events.

Consider these hypothetical observations:

| Source | Observation |
| --- | --- |
| OPNsense | Connection from 192.168.50.10 to 172.16.77.10:22 allowed |
| Ubuntu | Failed SSH authentication from 192.168.50.10 |
| Ubuntu | Multiple subsequent authentication failures from the same address |

Together, these records support an investigation into repeated authentication attempts. They do not independently establish who operated the source system or whether access was obtained.

Useful correlation fields include source and destination IPs, ports, protocol, usernames, session identifiers, and timestamps. NAT, shared addresses, and reused ports can complicate attribution.

## 8. SIEM Fundamentals

Security Information and Event Management (SIEM) platforms combine log collection and analysis with capabilities such as searching, correlation, detection rules, dashboards, and alerting.

A centralized syslog collector is not necessarily a SIEM. Centralized collection provides the data foundation on which more advanced analysis can be built.

## 9. Log Security and Retention

Logs may contain sensitive information, including usernames, internal addresses, and application activity. Access controls, encrypted transport, protected storage, and appropriate retention help preserve confidentiality and integrity.

Log rotation manages growing files; retention determines how long records are kept. Missing records can result from disabled logging, filtering, rotation, collection failures, or deliberate interference. An absence of evidence is not proof that activity did not occur.

---

Return to the [Exercise 08 README](README.md) or continue to the [walkthrough](08-walkthrough.md).
