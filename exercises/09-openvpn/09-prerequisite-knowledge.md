# Exercise 09 — Prerequisite Knowledge

## OpenVPN & Least-Privilege Access

This document introduces the concepts behind virtual private networks, secure remote access, certificate-based authentication, and access control.

## 1. Virtual Private Networks (VPNs)

A VPN establishes a logical connection across an underlying network. Secure remote-access VPNs use cryptographic mechanisms to protect traffic between a client and a VPN gateway.

| VPN type | Description |
| --- | --- |
| Remote-access VPN | Connects an individual client to a remote network. |
| Site-to-site VPN | Connects networks through VPN gateways. |

A VPN provides a protected communication path. It does not automatically make the connecting device trustworthy or authorize access to every internal resource.

## 2. Tunneling and Encapsulation

Tunneling carries network traffic inside another protocol. A VPN client encapsulates traffic for transport to a VPN gateway, which decapsulates it and forwards it according to routing and access policies.

```text
Remote client === Encrypted VPN tunnel === VPN gateway --- Internal service
```

Traffic between the client and gateway is protected by the VPN. Traffic beyond the gateway is not necessarily encrypted by the VPN itself; application protocols such as HTTPS or SSH can provide additional protection.

## 3. Cryptographic Fundamentals

| Concept | Function |
| --- | --- |
| Symmetric encryption | Uses shared secret keys to encrypt and decrypt data efficiently. |
| Asymmetric cryptography | Uses public and private keys for operations such as signatures and key agreement. |
| Integrity protection | Helps detect unauthorized modification of data. |
| Authentication | Establishes the identity of a communicating party. |

Modern secure VPNs typically use authenticated key establishment and symmetric authenticated encryption to protect tunnel traffic. Encryption alone does not establish that a remote peer is the intended party.

## 4. Public Key Infrastructure (PKI)

PKI is a system for establishing and managing trust through digital certificates and cryptographic keys.

| Component | Description |
| --- | --- |
| Certificate Authority (CA) | Issues and signs certificates that relying parties can validate. |
| Digital certificate | Binds a public key to an identity and includes validity and issuer information. |
| Public key | Can be distributed to other parties. |
| Private key | Must remain protected by its owner. |
| Certificate revocation list (CRL) | Identifies certificates revoked before their normal expiration. |

A client can validate a VPN server certificate against a trusted CA and verify the expected server identity. When client certificates are required, the server can also authenticate clients through their certificates and proof of private-key possession.

A certificate is not a private key. Compromise of a private key may allow impersonation and requires appropriate revocation and replacement procedures.

## 5. Authentication and Authorization

Authentication answers **who are you?** Authorization answers **what are you allowed to access?**

| Mechanism | Purpose |
| --- | --- |
| Client certificate | Authenticates possession of an issued private key. |
| Username and password | Authenticates a user through credentials. |
| Multifactor authentication (MFA) | Requires evidence from distinct authentication factor categories. |
| Firewall or access policy | Determines permitted network resources and services. |

A successful VPN connection does not establish authorization to every system. Certificates and passwords are not automatically MFA unless the implementation actually enforces distinct factors.

## 6. OpenVPN

OpenVPN is VPN software that uses TLS-based security mechanisms in its common client-server mode. It supports UDP and TCP transports; UDP port 1194 is a common default, but deployments may use other ports and protocols.

| Term | Description |
| --- | --- |
| Control channel | Handles authentication, negotiation, and key establishment. |
| Data channel | Carries protected tunneled traffic. |
| TUN interface | Virtual Layer 3 interface carrying IP packets. |
| TAP interface | Virtual Layer 2 interface carrying Ethernet frames. |
| Tunnel network | Address range used for VPN tunnel endpoints. |

The VPN transport connection and the traffic inside the tunnel are separate. A firewall rule permitting the VPN listener does not necessarily permit tunneled traffic to internal services.

## 7. VPN Routing

VPN clients require routes to reach networks through the tunnel. Return traffic must also have a valid path back to the client.

| Routing model | Description |
| --- | --- |
| Split tunnel | Selected traffic uses the VPN; other traffic follows existing routes. |
| Full tunnel | Default traffic is directed through the VPN, subject to configured exceptions and protocol support. |

Routing determines where traffic is sent; firewall policy determines whether that traffic is permitted. A route to an internal subnet is not equivalent to authorization to access it.

Tunnel address ranges should avoid overlapping with networks the client already uses, since overlap can create ambiguous routing behavior.

## 8. Least-Privilege VPN Access

Least privilege limits access to what is necessary for an authorized function. For remote access, this means controlling which users or devices may connect and which resources they may reach after connecting.

An illustrative policy for a VPN client in this lab:

| Destination | Service | Decision |
| --- | --- | --- |
| Ubuntu (172.16.77.10) | HTTPS or another explicitly authorized service | Allow only if required and available |
| Ubuntu (172.16.77.10) | SSH | Deny unless administrative access is required |
| Debian (172.16.77.11) | Unapproved services | Deny |

This is a conceptual policy, not a description of the lab's current VPN configuration or available HTTPS services.

Restricting access reduces the resources exposed if a VPN account or endpoint is compromised. Host-based controls remain useful even when a VPN gateway enforces access restrictions.

## 9. VPN Validation and Monitoring

A secure remote-access configuration should be validated for both functionality and restrictions.

| Observation | What it establishes |
| --- | --- |
| VPN authentication succeeds | The configured authentication criteria were satisfied. |
| Authorized service is reachable | The tested route and access policy permit that connection. |
| Unauthorized service is unreachable | The tested connection failed; logs help establish why. |
| VPN session log | Records session activity according to logging configuration. |

VPN logs may record client identities, assigned tunnel addresses, connection times, and authentication failures. Correlating these records with firewall and endpoint logs provides additional context. A VPN connection alone is not proof of legitimate activity.

---

Return to the [Exercise 09 README](README.md) or continue to the [walkthrough](09-walkthrough.md).
