# Exercise 9 — OpenVPN & Least-Privilege Access

**Difficulty:** Intermediate  
**Focus:** Remote-access VPNs, PKI, tunnel routing, authentication and authorization  
**Platform:** OPNsense, Kali Linux, Ubuntu Server, Debian, VirtualBox

## Overview

Deploy a certificate-authenticated OpenVPN tunnel and restrict the authenticated client to a single internal service. Validate routing, access enforcement and centralized firewall evidence before restoring the baseline.

For configuration, commands and screenshots, see the [step-by-step walkthrough](09-walkthrough.md).

## Scenario

An external client requires access to an internal web application without access to administrative or logging services. Establish a secure remote-access path and enforce least privilege at the VPN gateway.

## Learning Objectives

- Establish certificate-based mutual authentication using an internal CA.
- Configure a routed OpenVPN tunnel and verify its assigned address.
- Identify and resolve competing routes to the protected network.
- Distinguish VPN authentication from resource authorization.
- Enforce service-specific access and validate firewall decisions using centralized logs.

## Prerequisites

Complete the [Lab Environment Setup](../../Lab%20Environment%20Setup.md), [prerequisite knowledge](09-prerequisite-knowledge.md), and centralized logging configuration from Exercise 8.

| Component | Address | Role |
|---|---|---|
| Kali | `192.168.50.10` | External VPN client |
| OPNsense WAN | `192.168.50.1` | VPN endpoint, UDP 1194 |
| OPNsense LAN | `172.16.77.1` | Internal gateway |
| VPN network | `10.8.0.0/24` | Tunnel subnet |
| Ubuntu | `172.16.77.10` | HTTP and SSH server |
| Debian | `172.16.77.11` | TCP syslog collector |

Keep all networks isolated. Verify clocks, services and baseline WAN restrictions before testing.

## Assessment Tasks

1. Verify the baseline and create the CA, server and client certificates.
2. Configure an OpenVPN instance and a narrowly scoped WAN transport rule.
3. Export and protect the client profile.
4. Establish the tunnel and verify route selection.
5. Demonstrate that authentication alone does not authorize internal access.
6. Permit only HTTP to Ubuntu and verify allowed and denied traffic using centralized logs.
7. Remove exercise-specific infrastructure and validate baseline restoration.

## Success Criteria

| Check | Required result |
|---|---|
| VPN authentication | Tunnel established with a trusted client certificate |
| Routing | Internal traffic uses tun0; VPN endpoint remains reachable via eth0 |
| Before authorization | HTTP, SSH and syslog blocked |
| After authorization | HTTP returns 200 OK; SSH and syslog remain blocked |
| Firewall evidence | Matching VPN source, destination, port and pass/block decisions |
| Cleanup | VPN removed; original WAN restrictions and centralized logging operational |

## Knowledge Check

1. How does a certificate authority establish trust between a VPN client and server?
2. Why should a VPN client verify the server's certificate identity as well as its issuing CA?
3. How can competing routes to the same destination cause traffic to bypass an established VPN tunnel?
4. Why does successful VPN authentication not imply authorization to internal services?
5. What are the security limitations of using a dynamically assigned tunnel IP as the sole basis for an access rule?
6. Which portions of an HTTP connection are protected by a remote-access VPN, and why might HTTPS still be necessary?

## Cleanup and Safety

Disconnect the client, remove the exercise-specific rules, VPN instance, certificates, CA and exported profile. Retain NTP, centralized logging and historical evidence. Never publish private keys or complete exported VPN profiles. Certificate-only authentication and plain HTTP are used for this isolated demonstration, not as a production remote-access design.
