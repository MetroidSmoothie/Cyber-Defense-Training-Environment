# Exercise 7 — Suricata IDS & Detection Engineering

**Difficulty:** Intermediate  
**Focus:** Network intrusion detection, signature analysis, detection tuning, and custom detection engineering  
**Platform:** OPNsense, Suricata, Kali Linux, Ubuntu Server, VirtualBox

## Overview

Configure Suricata to monitor the WAN interface, investigate why an existing reconnaissance signature fails to detect test traffic, and validate an alternative signature. Develop a custom signature based on observed packet characteristics and evaluate its detection coverage through positive and negative testing.

For commands, output explanations, and screenshots, see the [step-by-step walkthrough](07-walkthrough.md).

## Scenario

An external host is conducting network reconnaissance against an internal server. Your task is to establish network intrusion detection, investigate a gap in signature coverage, and develop and validate detection logic without changing the perimeter firewall policy.

## Learning Objectives

- Configure passive network intrusion detection and install third-party rulesets.
- Interpret signature syntax and environment-specific network variables.
- Compare detection criteria with captured network traffic.
- Validate existing signatures and investigate IDS alerts.
- Develop, integrate, and test a custom Suricata signature.
- Evaluate detection limitations and restore the lab baseline.

## Prerequisites

Complete the [Lab Environment Setup](../../Lab%20Environment%20Setup.md) and review the [prerequisite knowledge](07-prerequisite-knowledge.md).

| Component | Address | Role |
|---|---|---|
| Kali | `192.168.50.10/24` | External testing host |
| OPNsense WAN (`em0`) | `192.168.50.1/24` | IDS monitoring interface |
| OPNsense LAN (`em1`) | `172.16.77.1/24` | Management and internal gateway |
| Ubuntu | `172.16.77.10/24` | Protected server |

Confirm Suricata is initially disabled and the original WAN firewall policy is intact. Internet access is temporarily required if the ET Open rulesets have not been downloaded. Restore isolation before testing.

## Assessment Tasks

1. **Establish IDS monitoring baseline.** Inspect the initial IDS configuration and monitoring interface.
2. **Enable and configure Suricata.** Enable passive WAN monitoring.
3. **Configure intrusion detection rules.** Download selected ET Open rulesets and restore network isolation.
4. **Generate suspicious traffic and identify a detection gap.** Analyze network variables, test a SYN scan signature, and compare its criteria with captured packets.
5. **Validate and investigate an existing IDS signature.** Trigger an ACK scan alert and interpret its fields.
6. **Develop and validate a custom detection signature.** Create native Suricata detection logic, validate and integrate it, and perform positive and negative testing.
7. **Restore lab baseline.** Remove custom files, restore original IDS settings, disable Suricata, and verify segmentation.

## Success Criteria

| Check | Required result |
|---|---|
| IDS monitoring | Suricata running in PCAP mode on WAN |
| Rulesets | Four selected ET Open rulesets installed |
| Network variables | Protected LAN correctly scoped during testing |
| Detection gap | Packet capture establishes a mismatch with SID 2000537 |
| Existing detection | ACK scan triggers SID 2000538 |
| Custom configuration | Syntax and combined configuration tests succeed; custom YAML automatically included |
| Positive test | SYN scan triggers local SID 1000001 |
| Negative test | ACK scan triggers existing signature without a new local SYN alert; ICMP does not match local signature |
| Restored baseline | Custom files removed, original variables restored, IDS stopped, no temporary NAT or default route, external ports filtered |

## Knowledge Check

1. How does passive IDS monitoring differ from inline intrusion prevention, and why can an IDS observe traffic blocked by a firewall?
2. How can an incorrectly scoped protected network cause a valid detection signature to miss relevant traffic?
3. Why can changes in packet characteristics reduce the effectiveness of an existing reconnaissance signature?
4. Why does a detection on destination port 443 not establish that an HTTPS session occurred?
5. What is the difference between validating a signature against selected test traffic and establishing comprehensive detection coverage?
6. Why might a signature matching a particular TCP window size generate false positives, and what additional context could improve its reliability?

## Cleanup and Safety

Perform testing only within the isolated lab. Remove the temporary NAT adapter before generating test traffic. Remove exercise-specific custom configuration files, restore original signature settings and network variables, and disable Suricata. Retain downloaded rulesets and historical alerts for future reference. Do not modify the original third-party signatures or perimeter firewall policy.

