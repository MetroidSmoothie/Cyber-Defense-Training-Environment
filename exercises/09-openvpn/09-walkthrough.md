# Exercise 9 — OpenVPN & Least-Privilege Access: Walkthrough

## 1. Verify the baseline

Review the [lab setup](../../Lab%20Environment%20Setup.md). Kali must use only its external adapter during testing; temporarily attach its LAN adapter for GUI administration and remove it before testing.

On Kali:

```bash
ip -br addr
ip route
ip route get 172.16.77.10
command -v openvpn
openvpn --version | head -n 3
timedatectl
```

OpenVPN 2.7.8 was installed.

 Verify the original route via `192.168.50.1` on `eth0`.

**Command explanation:**

- `command -v` — Locates an executable.
- `head -n 3` — Limits output to three lines.

On OPNsense:

```sh
ifconfig -l
netstat -rn -f inet
date -u
ntpq -c rv
```

Verify WAN/LAN routes, no upstream default route and internal NTP orphan mode (stratum 12).

 On Debian verify `timedatectl timesync-status`, `systemctl is-active rsyslog` and `ss -lntp | grep ':514'` from a root shell. On Ubuntu verify `chronyc sources -v` and `systemctl is-active apache2 ssh.socket rsyslog`. On Kali verify `timedatectl timesync-status` and `systemctl status systemd-timesyncd --no-pager`.

Verify external filtering on Kali:

```bash
ip route get 172.16.77.10
sudo nmap -Pn -sS -p 22,80,514 172.16.77.10
sudo nmap -Pn -sS -p 22,80,514 172.16.77.11
```

All tested ports were filtered.

**Command explanation:**

- `-Pn` — Skips host discovery.
- `-sS` — Performs a TCP SYN scan.

![kali pre vpn access baseline](<../../images/09-openvpn/kali-pre-vpn-access-baseline.png>)

A reboot exposed an OPNsense RTC interpretation issue and a Debian syslog startup ordering issue. The permanent corrections are described in the lab setup. Clocks were corrected before certificate creation, but a later discrepancy remained; do not infer precise cross-system timing from this exercise.

## 2. Create certificate infrastructure

In **System → Trust → Authorities**, create an internal self-signed CA named `Lab VPN CA`. Use RSA-3072, SHA256, a 3650-day lifetime, country United States, state Georgia, organization Network Security Lab and common name Lab VPN CA. Leave remaining optional fields blank. Save.

![opnsense vpn ca configuration](<../../images/09-openvpn/opnsense-vpn-ca-configuration.png>)

In **System → Trust → Certificates**, create two internal certificates:

| Field | Server | Client |
|---|---|---|
| Description | Lab VPN Server | Lab VPN Client |
| Type | Server Certificate | Client Certificate |
| Private key location | Save on this firewall | Save on this firewall |
| Key | RSA-3072 | RSA-3072 |
| Digest | SHA256 | SHA256 |
| Issuer | Lab VPN CA | Lab VPN CA |
| Lifetime | 365 days | 365 days |
| Country | United States | United States |
| State | Georgia | Georgia |
| Organization | Network Security Lab | Network Security Lab |
| Organizational unit | Blank | Network Security Lab |
| Common name | vpn.lab.local | kali-vpn-client |
| DNS SAN | vpn.lab.local | Blank |
| IP SAN | 192.168.50.1 | Blank |

Leave other optional identity fields blank. Save each certificate.

![opnsense openvpn server certificate](<../../images/09-openvpn/opnsense-vpn-server-certificate-configuration.png>)

 

![opnsense openvpn client certificate](<../../images/09-openvpn/opnsense-vpn-client-certificate-configuration.png>)

![opnsense vpn certificates verification](<../../images/09-openvpn/opnsense-vpn-certificates-verification.png>)

The CA signs both identities; the server and client certificates have distinct purposes. The client private key is later exported only to Kali.

## 3. Configure OpenVPN server

Navigate to **VPN → OpenVPN → Instances** and add an instance.

The objective is to provide controlled remote access to an internal web service without exposing that service directly on the WAN. Kali represents an external remote-access client, while OPNsense acts as both the VPN endpoint and the security boundary between the external and internal networks.

The VPN introduces a third logical network, `10.8.0.0/24`, without requiring another physical or VirtualBox network adapter. A TUN interface carries routed IP packets (Layer 3), rather than bridging Ethernet frames (Layer 2).

![Proposed VPN routing and access policy](<../../images/09-openvpn/diagram_step_3.1.png>)

The external network (`192.168.50.0/24`) carries the VPN transport. The tunnel network (`10.8.0.0/24`) provides addressing for the VPN endpoints, and the internal LAN (`172.16.77.0/24`) contains the protected resources. These networks have different functions even though they share the same firewall.

The Local Network setting advertises a route to the internal subnet to the VPN client. It does not grant permission to access that subnet. The intended policy is to permit only HTTP to Ubuntu and deny other internal access. Leaving Redirect gateway unset implements split tunneling: the internal subnet is advertised through the VPN without redirecting all client traffic through it.

| Setting | Value |
|---|---|
| Role / Description | Server / Lab OpenVPN Server |
| Enabled | Checked |
| Protocol / Port | UDP (IPv4) / 1194 |
| Bind address | 192.168.50.1 |
| Type / Topology | TUN / subnet |
| Server IPv4 | 10.8.0.0/24 |
| Server IPv6 / No Pool | Blank / unchecked |
| Certificate | Lab VPN Server |
| Verify Remote Certificate | Checked |
| Verify Client Certificate | require |
| Certificate Depth | One (Client+Server) |
| CRL / OCSP | None / unchecked |
| Authentication / Enforce local group | None / None |
| Strict User/CN Matching | No |
| Renegotiate time / Auth Token Lifetime | Blank |
| Local Network | 172.16.77.0/24 |
| Remote Network | Blank |
| Options / Push Options / Redirect gateway | Nothing selected |
| Register DNS | Unchecked |
| DNS domains, search list, DNS and NTP servers | Blank |

The initial configuration screenshot shows TLS static key set to None; the final exported profile contains `tls-crypt`, so the final configuration included a TLS protection key. Select `Lab VPN TLS Key` with mode `crypt (Encrypt and authenticate all control channel packets)`. Create the key using the instance advanced-mode TLS key controls if not already present. The key creation dialog itself was not captured. Do not publish key material.

![Server instance configuration](<../../images/09-openvpn/opnsense-openvpn-server-configuration(1).png>)

![opnsense openvpn server configuration(2)](<../../images/09-openvpn/opnsense-openvpn-server-configuration(2).png>)

![opnsense vpn tls static key](<../../images/09-openvpn/opnsense-vpn-tls-static-key.png>)

OpenVPN separates connection management from the transmission of user traffic using two logical channels. Both operate within the VPN connection, rather than requiring separate firewall ports.

![OpenVPN control and data channels](<../../images/09-openvpn/diagram_step_3.2.png>)

- **Control channel:** Uses TLS to establish the secure session, validate certificates, negotiate cryptographic parameters and exchange data-channel key material. The CA provides the trust anchor; the server and client prove possession of their respective private keys.
- **Data channel:** Carries encrypted IP packets, including application traffic such as HTTP. Its negotiated symmetric keys protect the confidentiality and integrity of the tunneled traffic.
- **TLS-crypt:** Adds encryption and authentication to control-channel packets using a shared static key. It helps conceal the TLS handshake from passive observers and reject packets that lack the shared key before normal TLS processing. It does not replace certificate authentication or the data-channel encryption keys.

The exported profile therefore contains several distinct cryptographic components. The CA certificate establishes trust, the client certificate and private key establish client identity, and the TLS-crypt key protects the control channel. This lab uses certificate-only authentication, not username/password authentication or MFA.

Save **and Apply**. Verify on OPNsense:

```sh
pgrep -lf openvpn
sockstat -4 -l | grep ':1194'
ifconfig -l
netstat -rn -f inet
```

**Command explanation:**

- `pgrep -lf` — Shows matching processes and full command lines.
- `sockstat -4 -l` — Lists IPv4 listening sockets.

The server listened on `192.168.50.1:1194`, created `ovpns1`, and installed the `10.8.0.0/24` route. Saving without applying did not start the instance.

![OpenVPN server running](<../../images/09-openvpn/opnsense-openvpn-service-verification.png>)

## 4. Permit VPN transport

In **Firewall → Rules**, add an enabled quick inbound IPv4 UDP pass rule on WAN, origin Any, source `192.168.50.10/32`, source port Any, destination WAN address, destination port OpenVPN (1194), logging enabled, keep state, gateway None. Description: `EX09 - Allow Kali OpenVPN`. Leave inversion unchecked. Save and apply.

![WAN transport rule](<../../images/09-openvpn/opnsense-wan-openvpn-allow-rule(1).png>)
![WAN transport rule details](<../../images/09-openvpn/opnsense-wan-openvpn-allow-rule(2).png>)

Interface origin must remain Any for an inbound rule; received-on matching is for outbound rules. This exception permits the VPN transport, not access to internal services.

There are two separate firewall decisions in this design. The WAN rule controls whether the external client can reach the OpenVPN listener; the OpenVPN interface policy controls what the client can reach after its tunneled packets have been decrypted.

![WAN transport permission does not authorize LAN access](<../../images/09-openvpn/diagram_step_4.png>)

The outer packet originates from Kali's external address (`192.168.50.10`) and is destined for the firewall's WAN address (`192.168.50.1`) on UDP 1194. This is traffic addressed to the firewall itself, not a port forward to Ubuntu or Debian.

The source port remains Any because the client uses an ephemeral local port. Keep state allows matching return traffic without a separate inbound exception for each response. The `/32` source restriction limits this lab's VPN transport exception to Kali's external IP address; it is not a substitute for cryptographic authentication.

After successful authentication, the firewall decrypts the inner packets and evaluates them against the OpenVPN interface policy. No internal access rule has been created at this stage, so the WAN exception alone cannot authorize HTTP, SSH or syslog.

## 5. Export and inspect the client profile

In **VPN → OpenVPN → Client Export**, select `Lab OpenVPN Server udp4:1194`, File Only, hostname `192.168.50.1`, port 1194, random local port and validate server subject checked. Leave Windows certificate store, password-save restriction and OTP unchecked; custom config blank. Export the **Lab VPN Client** row, not the server certificate.

![Client export](<../../images/09-openvpn/opnsense-openvpn-client-export-configuration.png>)

On Kali, move the downloaded file to a dedicated directory and restrict permissions:

```bash
mkdir -p ~/vpn
mv ~/Downloads/Lab_OpenVPN_Server_kali_vpn_client.ovpn ~/vpn/lab-vpn.ovpn
chmod 600 ~/vpn/lab-vpn.ovpn
grep -E '^(client|dev|proto|remote |remote-cert-tls|verify-x509-name|nobind|auth-user-pass|<(ca|cert|key|tls-crypt|tls-auth)>)' ~/vpn/lab-vpn.ovpn
ls -l ~/vpn/lab-vpn.ovpn
```

Adjust the download path if necessary.

**Command explanation:**

- `chmod 600` — Restricts reading and writing to the owner.
- `grep -E` — Uses extended regular expressions to display selected directives and opening tags without exposing private key contents.

The profile included the remote endpoint, server subject verification, server certificate purpose check, CA, client certificate, private key and TLS-crypt block. No username/password directive appeared.

![Client profile inspection](<../../images/09-openvpn/kali-openvpn-client-profile-verification.png>)

## 6. Establish and verify the tunnel

Disable Kali's temporary LAN adapter. Verify baseline access:

```bash
ip -br addr
ip route
ip route get 172.16.77.10
ping -c 4 192.168.50.1
nc -zv -w 3 172.16.77.10 22
nc -zv -w 3 172.16.77.10 80
```

WAN ping succeeds; both internal TCP connections time out.

**Command explanation:**

- `nc -z` — Tests a port without sending application data.
- `-v` — Reports details.
- `-w 3` — Sets a three-second timeout.

![Pre-VPN baseline](<../../images/09-openvpn/kali-openvpn-network-isolation.png>)

Connect:

```bash
sudo openvpn --config ~/vpn/lab-vpn.ovpn
```

Wait for `Initialization Sequence Completed`. The client established a peer connection to `192.168.50.1:1194` and received `10.8.0.2/24` on `tun0`. The deprecated persist-key and legacy cipher fallback notices did not prevent connection; do not enable obsolete BF-CBC merely to silence the notice.

![Tunnel established](<../../images/09-openvpn/kali-openvpn-connection-established.png>)

Successful initialization creates a virtual network interface on Kali alongside its existing external interface. The two addresses are not interchangeable: `eth0` retains the address used to reach the VPN server, while `tun0` receives an address within the VPN subnet.

![Established encrypted tunnel with default deny](<../../images/09-openvpn/diagram_step_6.2(1).png>)

When routing selects `tun0`, an internal packet can have source `10.8.0.2` and destination `172.16.77.10`. OpenVPN protects that packet and transports it inside UDP traffic between `192.168.50.10` and `192.168.50.1:1194`. OPNsense removes the outer encapsulation and evaluates the inner packet on its OpenVPN interface (`ovpns1`).

The encrypted tunnel ends at OPNsense, not at Ubuntu or Debian. If HTTP is subsequently authorized, it is forwarded onto the LAN as ordinary HTTP; the VPN does not provide end-to-end HTTPS protection. At this point the tunnel is established, but the expected internal policy is still default deny. Route selection must be verified before testing that policy.

In a second terminal:

```bash
ip -br addr
ip route
ip route get 172.16.77.10
ip route get 192.168.50.1
```

The existing static route to `172.16.77.0/24` via eth0 had metric 100; the VPN route via `10.8.0.1` on tun0 had metric 200. For equal destination prefixes the lower metric was preferred, so traffic still used eth0.

![Routing conflict](<../../images/09-openvpn/kali-openvpn-routing-conflict.png>)

A routing table can contain multiple routes to the same destination network. Linux first considers the applicable routing policy and longest matching prefix; among these competing routes with identical `/24` prefixes in the same table, the lower metric is preferred.

![Competing routes and metric precedence](<../../images/09-openvpn/diagram_step_6.2(2).png>)

The original static route (metric 100) was installed during lab setup to send internal-network traffic through the firewall's WAN interface. OpenVPN added a second route (metric 200) to the same subnet through the tunnel. Although the VPN was connected, the original route still won.

This matters because a failed connection over `eth0` would only demonstrate the existing WAN filtering, not the OpenVPN firewall policy.

**Command explanation:**

- `ip route get` — Shows the actual selected path and source address for a destination, making it more useful here than simply checking that `tun0` exists.

Adding a temporary metric-50 route makes the VPN path preferred while preserving the original persistent route. The route to the VPN server itself must remain on `eth0` so that the encrypted transport does not depend on its own tunnel. The adjustment is intentionally temporary and disappears when the tunnel interface is removed.

Add a temporary preferred route without changing NetworkManager:

```bash
sudo ip route add 172.16.77.0/24 via 10.8.0.1 dev tun0 metric 50
ip route
ip route get 172.16.77.10
ip route get 192.168.50.1
```

Ubuntu traffic now uses tun0 with source `10.8.0.2`; the VPN endpoint still uses eth0 with source `192.168.50.10`. Reapply the temporary route after reconnecting if needed.

![Corrected route selection](<../../images/09-openvpn/kali-openvpn-tunnel-routing-verification.png>)

## 7. Validate access before authorization

```bash
nc -nzv -w 3 172.16.77.10 22
nc -nzv -w 3 172.16.77.10 80
nc -nzv -w 3 172.16.77.11 514
```

**New parameter:**

- `-n` — Disables DNS resolution.

All three connections timed out despite successful VPN authentication.

![kali openvpn pre authorization testing](<../../images/09-openvpn/kali-openvpn-pre-authorization-testing.png>)

Authentication answers **who is connecting**; authorization answers **what that authenticated identity is permitted to access**. Encryption protects traffic in transit but does not itself grant access to a protected resource.

![Authenticated VPN client denied internal services](<../../images/09-openvpn/diagram_step_7.png>)

The client has successfully established a certificate-authenticated tunnel and is now routing internal traffic through it. Nevertheless, the firewall has no matching pass rule for these internal services. This is the intended default-deny posture: establishing a trusted communication channel does not imply unrestricted trust in the client.

The three timeouts alone do not prove the firewall caused the failures. The centralized firewall logs below provide stronger evidence by identifying the tunnel interface, source VPN address, destination addresses, destination ports and block decisions. This distinguishes VPN-policy enforcement from a routing problem or an unavailable service.

On Debian as root:

```bash
grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '10.8.0.2,' | tail -n 10
```

**Command explanation:**

- `grep -F` — Matches literal text.

The logs show `ovpns1,match,block,in` for SSH, HTTP and syslog. Repeated entries represent repeated connection attempts or retransmissions, not necessarily separate sessions.

![Blocked VPN traffic](<../../images/09-openvpn/debian-openvpn-blocked-traffic-logs.png>)

## 8. Implement least-privilege access

Temporarily restore GUI access using Kali's LAN adapter. Add an enabled quick inbound IPv4 TCP pass rule in **Firewall → Rules**:

| Field | Value |
|---|---|
| Description | EX09 - Allow VPN HTTP to Ubuntu |
| Interface (rule) / origin | OpenVPN (Group) / Any |
| Source / source port | 10.8.0.2/32 / Any |
| Destination / port | 172.16.77.10/32 / HTTP (80) |
| Log / State | Enabled / keep state |
| Gateway | None |

Leave inversions unchecked. Save and apply. No explicit SSH or syslog block rule is needed; default deny remains in effect. The address-based rule is appropriate for the observed single client, not a durable identity-based policy with a dynamic address pool.

![HTTP authorization rule](<../../images/09-openvpn/opnsense-openvpn-http-allow-rule(1).png>)
![HTTP authorization rule details](<../../images/09-openvpn/opnsense-openvpn-http-allow-rule(2).png>)

The next step is to grant only the access required by the scenario: a remote client needs to reach Ubuntu's web service, but has no business requirement to administer Ubuntu over SSH or submit logs to Debian. The authorization rule is therefore placed on the OpenVPN group, where the decrypted client traffic is evaluated.

![Least-privilege HTTP access policy](<../../images/09-openvpn/diagram_step_8.png>)

The rule matches the observed VPN client address (`10.8.0.2/32`), one destination host (`172.16.77.10/32`), and one destination service (TCP 80). It does not permit all traffic to Ubuntu, all traffic from the VPN subnet, or all traffic to the LAN. Stateful filtering permits the corresponding HTTP responses without a broad reverse-direction rule.

SSH to the same Ubuntu host remains blocked because TCP 22 does not match the permitted destination port. Syslog to Debian remains blocked because neither its destination address nor TCP 514 matches the rule. This protects both administrative access and the centralized logging infrastructure from unnecessary remote exposure.

The source address is the observed tunnel address, not Kali's external IP. Since the lab uses a dynamic VPN pool, this rule is not a permanent binding between a certificate identity and an IP address. A production design would require reliable identity-to-policy mapping, such as controlled per-client address assignments, and appropriate certificate revocation and authentication controls.

Validation must demonstrate both the permitted action and the continued denial of unauthorized actions. The HTTP response and centralized pass/block records below establish those outcomes for the tested services.

Disable Adapter 2, reconnect the VPN if needed and reapply the metric adjustment. Verify the assigned address is still `10.8.0.2`.

```bash
ip route get 172.16.77.10
nc -nzv -w 3 172.16.77.10 80
nc -nzv -w 3 172.16.77.10 22
nc -nzv -w 3 172.16.77.11 514
wget --spider -S -T 5 -t 1 http://172.16.77.10
```

**Command explanation:**

- `--spider` — Checks resource availability without downloading it.
- `-S` — Displays server headers.
- `-T 5` — Sets timeout.
- `-t 1` — Limits attempts.

HTTP was open and returned `HTTP/1.1 200 OK`; SSH and syslog timed out. Netcat labels TCP 514 as shell based on its service mapping, but Debian uses it for syslog.

![Least-privilege validation](<../../images/09-openvpn/kali-openvpn-least-privilege-validation.png>)

On Debian:

```bash
grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '10.8.0.2,' | tail -n 10
```

| Firewall time (UTC) | Destination | Port | Inbound VPN decision |
|---|---|---|---|
| 23:49:58 | 172.16.77.10 | 80 | Pass |
| 23:49:58 | 172.16.77.10 | 22 | Block |
| 23:50:01 | 172.16.77.11 | 514 | Block |
| 23:50:04 | 172.16.77.10 | 80 | Pass |

The `em1,match,pass,out` events additionally show permitted HTTP traffic forwarded to the LAN. Kali's wget timestamp and Ubuntu's HTTP Date header differed by approximately 2 hours 42 minutes; the cause remains unverified. Use interface, addresses, ports and decisions rather than precise cross-system time correlation here.

![Centralized least-privilege logs](<../../images/09-openvpn/debian-openvpn-least-privilege-logs.png>)

## 9. Cleanup and baseline restoration

Press Ctrl+C in the OpenVPN terminal. Verify:

```bash
ip -br addr
ip route
ip route get 172.16.77.10
```

Both tunnel routes and tun0 disappeared automatically; the original static route remained.

![Client disconnected](<../../images/09-openvpn/kali-openvpn-disconnection-verification.png>)

Temporarily enable GUI access. Delete `EX09 - Allow Kali OpenVPN` and `EX09 - Allow VPN HTTP to Ubuntu`, apply changes, then delete `Lab OpenVPN Server` under VPN → OpenVPN → Instances and apply. Preserve existing ICMP and NTP rules. Verify on OPNsense:

```sh
pgrep -lf openvpn
sockstat -4 -l | grep ':1194'
ifconfig -l
netstat -rn -f inet
```

No OpenVPN process, listener, ovpns1 or VPN subnet route remained.

![Server removed](<../../images/09-openvpn/opnsense-openvpn-service-removal.png>)

Delete Lab VPN Client and Lab VPN Server certificates before deleting Lab VPN CA. Remove any exercise-specific TLS static key if separately retained and no longer referenced; this was not independently verified. Do not remove unrelated certificates. On Kali:

```bash
rm ~/vpn/lab-vpn.ovpn
rmdir ~/vpn
```

Remove any duplicate exported profiles.

**Command explanation:**

- `rmdir` — Only removes an empty directory.

Retain the installed OpenVPN package. Disable the temporary LAN adapter and verify:

```bash
ip -br addr
ip route get 172.16.77.10
ping -c 4 192.168.50.1
nc -nzv -w 3 172.16.77.10 80
nc -nzv -w 3 172.16.77.10 22
nc -nzv -w 3 172.16.77.11 514
```

Kali had only eth0 and lo, used the original route, received all four WAN ping replies and timed out on all three protected services.

![Kali baseline restored](<../../images/09-openvpn/kali-openvpn-baseline-restored.png>)

On Debian as root:

```bash
systemctl is-active rsyslog
ss -lntp | grep ':514'
grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '192.168.50.10,' | tail -n 10
```

Rsyslog remained active and listening on `172.16.77.11:514`. Logs show WAN ICMP permitted and HTTP, SSH and syslog denied on em0. Centralized logging and original segmentation were preserved.

![Collector baseline restored](<../../images/09-openvpn/debian-openvpn-baseline-restored.png>)

Functional testing is complete. Resolve the outstanding clock discrepancy before Exercise 10. Retain historical logs and NTP infrastructure.
