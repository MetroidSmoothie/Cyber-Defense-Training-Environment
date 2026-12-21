# Exercise 8 — Centralized Syslog & Event Correlation

**Difficulty:** Intermediate  
**Focus:** Time synchronization, centralized logging, cross-source event correlation, incident reconstruction  
**Platform:** OPNsense, Debian, Ubuntu Server, Kali Linux, VirtualBox

## Overview

Establish a common time reference and centralized syslog collector, forward firewall and host events, and reconstruct a controlled SSH authentication incident using evidence from multiple systems.

For commands, output explanations, and screenshots, see the [step-by-step walkthrough](08-walkthrough.md).

## Scenario

An external host attempts to access a protected SSH server. Determine whether the firewall permitted the connection and what happened at the authentication layer using logs collected on a separate system.

## Learning Objectives

- Configure internal NTP and verify client synchronization.
- Configure a TCP syslog receiver and remote forwarding.
- Interpret syslog timestamps and time zone offsets.
- Distinguish firewall decisions from authentication outcomes.
- Correlate events using timestamps, addresses and transport ports.
- Reconstruct an evidence-based incident timeline.

## Prerequisites

Complete the [Lab Environment Setup](../../Lab%20Environment%20Setup.md) and review the [prerequisite knowledge](08-prerequisite-knowledge.md).

| Component | Address | Role |
|---|---|---|
| Kali | `192.168.50.10` | External testing host |
| OPNsense WAN | `192.168.50.1` | Firewall and external NTP endpoint |
| OPNsense LAN | `172.16.77.1` | Internal NTP and firewall log source |
| Ubuntu | `172.16.77.10` | SSH server and log source |
| Debian | `172.16.77.11` | Centralized syslog collector |

Use only isolated lab networks during testing. Ensure SSH is available on Ubuntu and the original WAN deny policy is intact. If NTP and syslog were configured during initial provisioning, verify them rather than duplicating configuration.

## Assessment Tasks

1. Establish a common time reference across the four VMs.
2. Configure and validate the centralized syslog receiver.
3. Forward Ubuntu and OPNsense events and verify ingestion.
4. Generate and identify denied external SSH traffic.
5. Temporarily permit SSH and generate failed authentication events.
6. Correlate firewall and authentication logs and reconstruct a timeline.
7. Remove the temporary SSH exception and verify continued logging.

## Success Criteria

| Check | Required result |
|---|---|
| Time synchronization | Clients synchronize to OPNsense; offsets are interpretable |
| Collector | Debian listens on TCP 514 at its LAN address |
| Forwarding | Separate source-specific log files contain test events |
| Firewall evidence | Denied and permitted SSH traffic is recorded |
| Authentication evidence | Three failed passwords are recorded |
| Correlation | Matching source IP, source port and chronological timestamps |
| Cleanup | SSH blocked again; NTP and centralized logging remain operational |

## Knowledge Check

1. Why is a common time reference important when investigating events across multiple systems?
2. How does an isolated NTP orphan server differ from an externally synchronized time source?
3. What investigative advantages does centralized logging offer over relying exclusively on local logs?
4. Why can a timestamp without a time zone offset lead to an incorrect incident timeline?
5. Why is a matching source IP alone insufficient to associate a firewall event with a particular authentication session?
6. What limitations remain when syslog is transported over TCP without encryption, sender authentication or persistent forwarding queues?

## Cleanup and Safety

Remove the temporary SSH rule and any associated states. Restore Kali's external-only connectivity and confirm SSH is blocked. Retain NTP, the scoped NTP rule, syslog forwarding, the collector and historical logs. Plain TCP syslog is used only within this isolated training environment.

