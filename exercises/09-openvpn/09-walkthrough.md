# Exercise 9 — OpenVPN & Least-Privilege Access: Walkthrough

## 1. Verify the baseline

Review the [lab setup](../../Lab%20Environment%20Setup.md). Kali must use only its external adapter during testing; temporarily attach its LAN adapter for GUI administration and remove it before testing.

<!-- Diagram: original OpenVPN architecture -->

On Kali:

```bash
ip -br addr
ip route
ip route get 172.16.77.10
command -v openvpn
openvpn --version | head -n 3
timedatectl
```

OpenVPN 2.7.8 was installed. Verify the original route via `192.168.50.1` on `eth0`. `command -v` locates an executable and `head -n 3` limits output to three lines.

On OPNsense:

```sh
ifconfig -l
netstat -rn -f inet
date -u
ntpq -c rv
```

Verify WAN/LAN routes, no upstream default route and internal NTP orphan mode (stratum 12). On Debian verify `timedatectl timesync-status`, `systemctl is-active rsyslog` and `ss -lntp | grep ':514'` from a root shell. On Ubuntu verify `chronyc sources -v` and `systemctl is-active apache2 ssh.socket rsyslog`. On Kali verify `timedatectl timesync-status` and `systemctl status systemd-timesyncd --no-pager`.

A reboot exposed an OPNsense RTC interpretation issue and a Debian syslog startup ordering issue. The permanent corrections are described in the lab setup. Clocks were corrected before certificate creation, but a later discrepancy remained; do not infer precise cross-system timing from this exercise.

## 2. Create certificate infrastructure

<!-- Diagram: original certificate infrastructure -->

In **System → Trust → Authorities**, create an internal self-signed CA named `Lab VPN CA`. Use SHA256 and an appropriate RSA key and validity period; the CA must remain valid throughout the exercise. The exact saved CA key size and lifetime were not captured in the available evidence.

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

Leave other optional identity fields blank. Save each certificate. The CA signs both identities; the server and client certificates have distinct purposes. The client private key is later exported only to Kali.

## 3. Configure OpenVPN server

Navigate to **VPN → OpenVPN → Instances** and add an instance.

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

The initial configuration screenshot shows TLS static key set to None; the final exported profile contains `tls-crypt`, so the final configuration included a TLS protection key. Use a matching TLS-crypt key on the server and client. The exact GUI key creation settings were not captured here. Do not publish key material.

![Server instance configuration](../../images/09-openvpn/opnsense-openvpn-server-configuration(1).webp)

Save **and Apply**. Verify on OPNsense:

```sh
pgrep -lf openvpn
sockstat -4 -l | grep ':1194'
ifconfig -l
netstat -rn -f inet
```

`pgrep -lf` shows matching processes and full command lines; `sockstat -4 -l` lists IPv4 listening sockets. The server listened on `192.168.50.1:1194`, created `ovpns1`, and installed the `10.8.0.0/24` route. Saving without applying did not start the instance.

![OpenVPN server running](../../images/09-openvpn/opnsense-openvpn-service-verification.webp)

## 4. Permit VPN transport

In **Firewall → Rules**, add an enabled quick inbound IPv4 UDP pass rule on WAN, origin Any, source `192.168.50.10/32`, source port Any, destination WAN address, destination port OpenVPN (1194), logging enabled, keep state, gateway None. Description: `EX09 - Allow Kali OpenVPN`. Leave inversion unchecked. Save and apply.

![WAN transport rule](../../images/09-openvpn/opnsense-wan-openvpn-allow-rule(1).webp)
![WAN transport rule details](../../images/09-openvpn/opnsense-wan-openvpn-allow-rule(2).webp)

Interface origin must remain Any for an inbound rule; received-on matching is for outbound rules. This exception permits the VPN transport, not access to internal services.

## 5. Export and inspect the client profile

In **VPN → OpenVPN → Client Export**, select `Lab OpenVPN Server udp4:1194`, File Only, hostname `192.168.50.1`, port 1194, random local port and validate server subject checked. Leave Windows certificate store, password-save restriction and OTP unchecked; custom config blank. Export the **Lab VPN Client** row, not the server certificate.

![Client export](../../images/09-openvpn/opnsense-openvpn-client-export.webp)

On Kali, move the downloaded file to a dedicated directory and restrict permissions:

```bash
mkdir -p ~/vpn
mv ~/Downloads/Lab_OpenVPN_Server_kali_vpn_client.ovpn ~/vpn/lab-vpn.ovpn
chmod 600 ~/vpn/lab-vpn.ovpn
grep -E '^(client|dev|proto|remote |remote-cert-tls|verify-x509-name|nobind|auth-user-pass|<(ca|cert|key|tls-crypt|tls-auth)>)' ~/vpn/lab-vpn.ovpn
ls -l ~/vpn/lab-vpn.ovpn
```

Adjust the download path if necessary. `chmod 600` restricts reading and writing to the owner; `grep -E` uses extended regular expressions to display selected directives and opening tags without exposing private key contents. The profile included the remote endpoint, server subject verification, server certificate purpose check, CA, client certificate, private key and TLS-crypt block. No username/password directive appeared.

![Client profile inspection](../../images/09-openvpn/kali-openvpn-client-profile-verification.webp)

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

WAN ping succeeds; both internal TCP connections time out. `nc -z` tests a port without sending application data, `-v` reports details and `-w 3` sets a three-second timeout.

![Pre-VPN baseline](../../images/09-openvpn/kali-openvpn-baseline.webp)

Connect:

```bash
sudo openvpn --config ~/vpn/lab-vpn.ovpn
```

Wait for `Initialization Sequence Completed`. The client established a peer connection to `192.168.50.1:1194` and received `10.8.0.2/24` on `tun0`. The deprecated persist-key and legacy cipher fallback notices did not prevent connection; do not enable obsolete BF-CBC merely to silence the notice.

![Tunnel established](../../images/09-openvpn/kali-openvpn-connection-established.webp)

<!-- Diagram: original established VPN tunnel architecture -->

In a second terminal:

```bash
ip -br addr
ip route
ip route get 172.16.77.10
ip route get 192.168.50.1
```

The existing static route to `172.16.77.0/24` via eth0 had metric 100; the VPN route via `10.8.0.1` on tun0 had metric 200. For equal destination prefixes the lower metric was preferred, so traffic still used eth0.

![Routing conflict](../../images/09-openvpn/kali-openvpn-routing-conflict.webp)

<!-- Diagram: original routing conflict and metric precedence -->

Add a temporary preferred route without changing NetworkManager:

```bash
sudo ip route add 172.16.77.0/24 via 10.8.0.1 dev tun0 metric 50
ip route
ip route get 172.16.77.10
ip route get 192.168.50.1
```

Ubuntu traffic now uses tun0 with source `10.8.0.2`; the VPN endpoint still uses eth0 with source `192.168.50.10`. Reapply the temporary route after reconnecting if needed.

![Corrected route selection](../../images/09-openvpn/kali-openvpn-tunnel-routing-verification.webp)

## 7. Validate access before authorization

```bash
nc -nzv -w 3 172.16.77.10 22
nc -nzv -w 3 172.16.77.10 80
nc -nzv -w 3 172.16.77.11 514
```

`-n` disables DNS resolution. All three connections timed out despite successful VPN authentication.

<!-- Diagram: original authentication without authorization -->

On Debian as root:

```bash
grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '10.8.0.2,' | tail -n 10
```

`grep -F` matches literal text. The logs show `ovpns1,match,block,in` for SSH, HTTP and syslog. Repeated entries represent repeated connection attempts or retransmissions, not necessarily separate sessions.

![Blocked VPN traffic](../../images/09-openvpn/debian-openvpn-blocked-traffic-logs.webp)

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

![HTTP authorization rule](../../images/09-openvpn/opnsense-openvpn-http-allow-rule(1).webp)
![HTTP authorization rule details](../../images/09-openvpn/opnsense-openvpn-http-allow-rule(2).webp)

<!-- Diagram: original least-privilege access policy -->

Disable Adapter 2, reconnect the VPN if needed and reapply the metric adjustment. Verify the assigned address is still `10.8.0.2`.

```bash
ip route get 172.16.77.10
nc -nzv -w 3 172.16.77.10 80
nc -nzv -w 3 172.16.77.10 22
nc -nzv -w 3 172.16.77.11 514
wget --spider -S -T 5 -t 1 http://172.16.77.10
```

`--spider` checks resource availability without downloading it, `-S` displays server headers, `-T 5` sets timeout and `-t 1` limits attempts. HTTP was open and returned `HTTP/1.1 200 OK`; SSH and syslog timed out. Netcat labels TCP 514 as shell based on its service mapping, but Debian uses it for syslog.

![Least-privilege validation](../../images/09-openvpn/kali-openvpn-least-privilege-validation.webp)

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

![Centralized least-privilege logs](../../images/09-openvpn/debian-openvpn-least-privilege-logs.webp)

## 9. Cleanup and baseline restoration

Press Ctrl+C in the OpenVPN terminal. Verify:

```bash
ip -br addr
ip route
ip route get 172.16.77.10
```

Both tunnel routes and tun0 disappeared automatically; the original static route remained.

![Client disconnected](../../images/09-openvpn/kali-openvpn-disconnection-verification.webp)

Temporarily enable GUI access. Delete `EX09 - Allow Kali OpenVPN` and `EX09 - Allow VPN HTTP to Ubuntu`, apply changes, then delete `Lab OpenVPN Server` under VPN → OpenVPN → Instances and apply. Preserve existing ICMP and NTP rules. Verify on OPNsense:

```sh
pgrep -lf openvpn
sockstat -4 -l | grep ':1194'
ifconfig -l
netstat -rn -f inet
```

No OpenVPN process, listener, ovpns1 or VPN subnet route remained.

![Server removed](../../images/09-openvpn/opnsense-openvpn-service-removal.webp)

Delete Lab VPN Client and Lab VPN Server certificates before deleting Lab VPN CA. Remove any exercise-specific TLS static key if separately retained and no longer referenced; this was not independently verified. Do not remove unrelated certificates. On Kali:

```bash
rm ~/vpn/lab-vpn.ovpn
rmdir ~/vpn
```

Remove any duplicate exported profiles. `rmdir` only removes an empty directory. Retain the installed OpenVPN package. Disable the temporary LAN adapter and verify:

```bash
ip -br addr
ip route get 172.16.77.10
ping -c 4 192.168.50.1
nc -nzv -w 3 172.16.77.10 80
nc -nzv -w 3 172.16.77.10 22
nc -nzv -w 3 172.16.77.11 514
```

Kali had only eth0 and lo, used the original route, received all four WAN ping replies and timed out on all three protected services.

![Kali baseline restored](../../images/09-openvpn/kali-openvpn-baseline-restored.webp)

On Debian as root:

```bash
systemctl is-active rsyslog
ss -lntp | grep ':514'
grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '192.168.50.10,' | tail -n 10
```

Rsyslog remained active and listening on `172.16.77.11:514`. Logs show WAN ICMP permitted and HTTP, SSH and syslog denied on em0. Centralized logging and original segmentation were preserved.

![Collector baseline restored](../../images/09-openvpn/debian-openvpn-baseline-restored.webp)

Functional testing is complete. Resolve the outstanding clock discrepancy before Exercise 10. Retain historical logs and NTP infrastructure.
