# Exercise 10 — Simulated Security Incident Investigation

**Difficulty:** Intermediate  
**Focus:** Endpoint telemetry, detection engineering, event correlation, incident investigation and response  
**Platform:** VirtualBox, OPNsense, Windows 11, Sysmon, Suricata, Debian, Ubuntu and Kali Linux

## Overview

This exercise serves as the capstone of the Network Security Project, bringing together the network security concepts and technologies introduced throughout the previous nine exercises while introducing Windows endpoint monitoring and incident investigation.

Participants provision a monitored Windows endpoint, prepare a benign incident simulator, configure network detection and logging, and investigate simulated suspicious activity using endpoint and network telemetry. The exercise concludes with targeted network blocking, artifact eradication and restoration of the lab environment.

[Exercise Walkthrough](10-walkthrough.md)

## Scenario

A Windows workstation on the protected network exhibits suspicious process execution, file activity, registry modifications and outbound HTTP communication with an external system. Participants assume the role of a security analyst responsible for investigating the activity, determining its scope, correlating evidence and implementing appropriate response actions.

A custom C# application generates controlled training artifacts and network activity. It is not actual malware and does not establish functional persistence, exfiltrate files or execute remotely supplied instructions.

## Learning Objectives

- Configure and validate Windows endpoint telemetry using Sysmon.
- Understand how application behavior generates observable security events.
- Develop and validate a custom network intrusion detection signature.
- Investigate process relationships, file activity, registry changes and network connections.
- Correlate endpoint, firewall, IDS and application logs to reconstruct an incident timeline.
- Identify and document indicators of compromise within the simulated scenario.
- Implement targeted network blocking and verify its effectiveness.
- Preserve evidence, remove simulated artifacts and restore the lab baseline.

## Prerequisites

- Complete the [Lab Environment Setup](../../Lab%20Environment%20Setup.md).
- Complete Exercises 1–9 or possess equivalent knowledge of the technologies introduced in those exercises.
- Review the [Prerequisite Knowledge](10-prerequisite-knowledge.md).
- Obtain appropriately licensed Windows 11 installation media and the resources required to provision an additional VM.

## Lab Systems

| System | IP Address | Role |
| --- | --- | --- |
| OPNsense | 192.168.50.1 / 172.16.77.1 | Firewall, IDS and network time source |
| Ubuntu Server | 172.16.77.10 | Internal application server and baseline connectivity validation |
| Debian | 172.16.77.11 | Centralized syslog collector |
| Windows 11 | 172.16.77.12 | Monitored endpoint and incident simulation host |
| Kali Linux | 192.168.50.10 | Simulated external HTTP endpoint |

## Incident Simulator

Participants may develop and compile the provided C# source code using the .NET 10 SDK or download the [precompiled Windows x64 executable](https://github.com/MetroidSmoothie/Cyber-Defense-Training-Environment/releases/tag/ex10-simulator-v1.0.0). Both options support the same investigation objectives.

Review the [Simulator Documentation](simulation/README.md) for source code, distribution instructions, and SHA-256 integrity verification.
## Assessment Tasks

| Task | Objective |
| --- | --- |
| 1. Lab Environment Preparation | Verify network isolation, baseline connectivity, time synchronization and centralized logging. |
| 2. Windows Endpoint Provisioning | Deploy Windows 11, configure Sysmon, validate endpoint telemetry and prepare the development environment if required. |
| 3. Incident Simulator Development | Review, develop and compile the benign C# simulator, or obtain and verify the precompiled executable. |
| 4. Network Detection and Logging | Configure the external HTTP endpoint, firewall logging and a custom Suricata detection signature. Validate the monitoring infrastructure. |
| 5. Incident Simulation | Execute the simulator and generate controlled endpoint and network activity. |
| 6. Incident Investigation | Analyze endpoint events, correlate firewall, IDS and HTTP server logs, identify simulated indicators and reconstruct the incident timeline. |
| 7. Incident Response and Recovery | Implement targeted network blocking, verify enforcement, preserve evidence, eradicate simulated artifacts and restore the lab baseline. |

## Success Criteria

- Windows endpoint telemetry captures the simulated process, file, registry and network activity.
- The custom Suricata signature detects the intended HTTP request.
- Firewall and IDS events are received by the centralized syslog collector.
- Relevant endpoint and network events are correlated using timestamps, process identifiers and network connection details.
- An incident timeline and simulated indicators are documented with supporting evidence and limitations.
- Targeted firewall blocking prevents subsequent communication with the simulated external endpoint, with enforcement confirmed through firewall logs.
- Simulated file and registry artifacts are removed and baseline security controls remain operational.

## Incident Report

You can choose to complete the [Incident Investigation Report](incident-report-template.md) using evidence collected throughout this exercise.

The report should document investigative findings, supporting evidence, event correlation, the incident timeline, response actions, recovery validation, and lessons learned.

# Knowledge Check

1. Why is endpoint telemetry important when network logs already record suspicious connections?
2. How can process relationships help establish the origin of suspicious activity?
3. What is the difference between a detection alert and confirmed evidence of malicious activity?
4. How do time synchronization and network connection details support correlation across independent log sources?
5. Why should indicators be evaluated in context before concluding that a system is compromised?
6. What is the difference between containment, eradication and recovery, and why should evidence be preserved before removing artifacts?

## Cleanup and Safety

Perform this exercise exclusively within the isolated lab environment. Do not execute the simulator on production or personal host systems. Keep Windows security controls enabled and use only fabricated training data.

Preserve relevant evidence before removing the simulated artifacts. Remove exercise-specific firewall and IDS configurations, stop the simulated HTTP service and verify the intended baseline security posture. Retain the simulator source, executable and historical evidence for future training or review.

The targeted network block demonstrates one containment technique; it does not represent comprehensive containment of a compromised endpoint.


