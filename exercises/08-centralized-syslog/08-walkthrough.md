# Exercise 8 — Centralized Syslog & Event Correlation

Complete the [Lab Environment Setup](../../Lab%20Environment%20Setup.md). This walkthrough records the infrastructure introduced during Exercise 8 and the controlled investigation. If the infrastructure is already provisioned, perform the verification commands rather than repeating configuration.

## Task 1 — Establish a common time reference

On each Linux guest, inspect `timedatectl` and `date -Is` (ISO-formatted time). On OPNsense, use `date` and `date -u` (UTC). The original clocks differed substantially; do not correlate historical events until their time references are understood.

![Debian baseline](../../images/08-centralized-syslog/debian-syslog-baseline.png)
![Ubuntu baseline 1](../../images/08-centralized-syslog/ubuntu-syslog-baseline(1).png)
![Ubuntu baseline 2](../../images/08-centralized-syslog/ubuntu-syslog-baseline(2).png)
![OPNsense baseline](../../images/08-centralized-syslog/opnsense-syslog-time-baseline.png)
![Kali baseline](../../images/08-centralized-syslog/kali-syslog-time-baseline.png)

### OPNsense internal NTP

Temporarily attach Kali Adapter 2 to `PFSense Network` for management. If it appears as `eth1`, use `sudo ip route replace 172.16.77.1/32 dev eth1` to reach the LAN GUI. Navigate to **Services → Network Time → General**. Retain the four existing pool entries, select **Do not use** for each, clear Prefer, set Orphan mode to `12`, leave Interfaces at All and Client mode unchecked. Save.

![NTP configuration](../../images/08-centralized-syslog/opnsense-ntp-server-configuration.png)

```sh
pgrep -lf ntpd
sockstat -4 -l | grep ':123'
grep -E 'orphan|server|pool' /var/etc/ntpd.conf
ntpq -pn
ntpq -c rv
```

`pgrep -lf` lists matching processes and full command lines; `sockstat -4 -l` lists IPv4 listening sockets; `ntpq -pn` displays peers numerically; `-c rv` requests system variables. Confirm UDP 123, `tos orphan 12`, and pool entries marked `noselect`. Pool DNS failures are expected without internet access.

![NTP service](../../images/08-centralized-syslog/opnsense-ntp-service-verification.png)
![Orphan mode](../../images/08-centralized-syslog/opnsense-ntp-orphan-mode-verification.png)

If the firewall clock is incorrect, obtain current UTC from the Windows host:

```powershell
(Get-Date).ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss")
```

Stop NTP using the GUI service control, set the OPNsense clock from its console with `date -u YYYYMMDDHHMM.SS` (replace with current UTC), then restart NTP. Wait for orphan mode to settle and verify `ntpq -c rv` reports stratum 12 and normal leap status. A restart can reset the waiting period; do not repeatedly restart while waiting.

![Clock correction](../../images/08-centralized-syslog/opnsense-ntp-clock-correction.png)

This supplies a common reference, not independently verified UTC accuracy. Set the firewall time zone to `Etc/UTC` under System settings.

### Ubuntu — chrony

```bash
systemctl status chrony --no-pager
chronyc sources -v
chronyc tracking
```

![Chrony baseline 1](../../images/08-centralized-syslog/ubuntu-chrony-baseline(1).png)
![Chrony baseline 2](../../images/08-centralized-syslog/ubuntu-chrony-baseline(2).png)

Edit `/etc/chrony/chrony.conf`: comment out both `sourcedir /run/chrony-dhcp` and `sourcedir /etc/chrony/sources.d`, then add `server 172.16.77.1 iburst`. `iburst` accelerates initial sampling. Preserve the other settings, including `makestep 1 3`.

```bash
sudo systemctl restart chrony
chronyc sources -v
chronyc tracking
timedatectl
```

Confirm `^*` for OPNsense, source stratum 12, client stratum 13, and normal leap status. Ubuntu already used UTC.

### Debian and Kali — systemd-timesyncd

Confirm the installed client using `systemctl list-unit-files | grep -Ei 'chrony|ntp|timesync'`. The `-E` flag enables extended regular expressions and `-i` ignores case.

On Debian edit `/etc/systemd/timesyncd.conf`:

```ini
[Time]
NTP=172.16.77.1
FallbackNTP=
```

On OPNsense create a WAN pass rule: IPv4 UDP, source `192.168.50.10/32`, destination WAN address, destination port 123, logging enabled, keep state, description `Allow Kali NTP Synchronization`. Save and apply.

![NTP rule 1](../../images/08-centralized-syslog/opnsense-ntp-allow-rule(1).png)
![NTP rule 2](../../images/08-centralized-syslog/opnsense-ntp-allow-rule(2).png)

On Kali edit `/etc/systemd/timesyncd.conf`:

```ini
[Time]
NTP=192.168.50.1
FallbackNTP=
```

On both clients:

```bash
sudo systemctl enable --now systemd-timesyncd
sudo systemctl restart systemd-timesyncd
sudo timedatectl set-timezone UTC
timedatectl timesync-status
timedatectl
```

Verify the intended server, stratum 12, normal leap status and `System clock synchronized: yes`. Check WAN logs for Kali UDP 123 pass events. After reboot allow time for resynchronization; persistent configuration does not guarantee immediate synchronization.

## Task 2 — Configure the centralized receiver

Install `rsyslog` on Debian during initial provisioning. If missing, use temporary NAT for package installation only, then remove it and restore the original routing and DNS. The documented installation was rsyslog 8.2504.0.

```bash
rsyslogd -v
systemctl status rsyslog --no-pager
```

![Installation](../../images/08-centralized-syslog/debian-rsyslog-installation-verification.png)

Verify isolation after removing temporary NAT:

```bash
ip -br addr
ip route
cat /etc/resolv.conf
systemctl is-active rsyslog
timedatectl
```

![Isolation restored](../../images/08-centralized-syslog/debian-rsyslog-isolation-restored.png)

Inspect `/etc/rsyslog.conf`, `/etc/rsyslog.d/` and `sudo ss -lntup | grep ':514'`. The default TCP listener was disabled and the include directive active. Create `/etc/rsyslog.d/10-remote-receiver.conf`:

```text
module(load="imtcp")

template(name="RemoteLogs" type="string"
         string="/var/log/remote/%FROMHOST-IP%/syslog.log")

ruleset(name="RemoteReceiver") {
    action(type="omfile" dynaFile="RemoteLogs")
}

input(type="imtcp"
      address="172.16.77.11"
      port="514"
      ruleset="RemoteReceiver")
```

The TCP input module receives events; the template groups them by observed sender IP; the dedicated ruleset writes remote messages separately from local logs. Binding to the LAN address is not sender authentication.

![Receiver configuration](../../images/08-centralized-syslog/debian-rsyslog-receiver-configuration.png)

```bash
sudo rsyslogd -N1
sudo systemctl restart rsyslog
systemctl status rsyslog --no-pager
sudo ss -lntp | grep ':514'
```

`-N1` validates configuration without starting a second daemon. Restart only after validation succeeds. Confirm TCP 514 is listening on `172.16.77.11`.

![Listener](../../images/08-centralized-syslog/debian-rsyslog-listener-verification.png)

## Task 3 — Configure and verify forwarding

### Ubuntu

```bash
nc -z -v -w 3 172.16.77.11 514
sudo nano /etc/rsyslog.d/90-remote-forwarding.conf
```

Add:

```text
*.* @@172.16.77.11:514
```

`*.*` selects all facilities and severities; `@@` selects TCP rather than UDP. Local logging remains intact.

![Ubuntu forwarding](../../images/08-centralized-syslog/ubuntu-rsyslog-forwarding-configuration.png)

```bash
sudo rsyslogd -N1
sudo systemctl restart rsyslog
systemctl is-active rsyslog
logger -t EX08 "Centralized syslog forwarding test from Ubuntu"
```

`logger -t` creates a local syslog message with a tag. On Debian:

```bash
sudo ls -R /var/log/remote/
sudo tail -n 10 /var/log/remote/172.16.77.10/syslog.log
```

`ls -R` lists directories recursively; `tail -n` shows the specified number of final lines.

![Ubuntu ingestion](../../images/08-centralized-syslog/debian-ubuntu-syslog-ingestion.png)

### OPNsense

Navigate to **System → Settings → Logging → Remote**. Add an enabled destination with TCP(4), hostname `172.16.77.11`, port 514, RFC5424 checked, duplicate suppression unchecked, description `Centralized Syslog Collector`. Clear Applications, Levels and Facilities selections to avoid explicit filters. Retain local logging. Save and apply.

![OPNsense forwarding](../../images/08-centralized-syslog/opnsense-syslog-forwarding-configuration.png)

Selecting all known applications instead of clearing the filter excluded the custom EX08 tag in the original test. RFC5424 preserves explicit time zone offsets; a timestamp at `11:20:14-05:00` is equivalent to `16:20:14+00:00`.

On OPNsense:

```sh
logger -p user.notice -t EX08 "RFC5424 centralized syslog test"
```

`-p` sets facility and severity. On Debian:

```bash
sudo ls -R /var/log/remote/
sudo grep 'EX08' /var/log/remote/172.16.77.1/syslog.log
sudo tail -n 5 /var/log/remote/172.16.77.1/syslog.log
```

![OPNsense test and offsets](../../images/08-centralized-syslog/debian-opnsense-syslog-test.png)

The collector now receives both sources. TCP does not provide encryption or sender authentication; this configuration also lacks persistent forwarding queues and dedicated remote-log rotation.

## Task 4 — Identify denied SSH traffic

Disable Kali Adapter 2 before testing. On Kali:

```bash
ip -br addr
ip route get 172.16.77.10
timedatectl
date -u
nc -z -v -w 3 172.16.77.10 22
```

Confirm the route uses `192.168.50.1` via `eth0` and SSH times out. On Debian:

```bash
sudo grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '192.168.50.10,172.16.77.10' | tail -n 5
```

`grep -F` matches a literal string. Identify WAN `em0`, block, inbound, TCP, destination port 22 and SYN flag `S`. Repeated SYNs with matching source ports and sequence numbers are retransmissions, not password attempts.

![Firewall denial](../../images/08-centralized-syslog/debian-centralized-firewall-denial.png)

## Task 5 — Generate permitted SSH and failed authentication events

Temporarily enable Kali's management adapter and access OPNsense. Under **Firewall → Rules → WAN**, create a logged pass rule, IPv4 TCP, source `192.168.50.10/32`, destination `172.16.77.10/32`, destination port 22, source port any, keep state, description `EX08 - Allow Kali SSH Correlation`. Save and apply. Disable Adapter 2 again.

On Kali:

```bash
ip route get 172.16.77.10
nc -n -z -v -w 3 172.16.77.10 22
```

`-n` suppresses DNS lookups. Confirm the WAN route and open SSH port.

![SSH connectivity](../../images/08-centralized-syslog/kali-ssh-correlation-connectivity.png)

```bash
date -u
ssh ubuntu@172.16.77.10
```

Verify the host key fingerprint against Ubuntu's console before accepting a new key. Enter an incorrect password three times; do not enter the correct password.

![Failed authentication](../../images/08-centralized-syslog/kali-ssh-authentication-failures.png)

## Task 6 — Correlate events and reconstruct the timeline

On Debian:

```bash
sudo grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '192.168.50.10,172.16.77.10' | tail -n 5
```

![Firewall pass events](../../images/08-centralized-syslog/debian-centralized-firewall-allowed.png)

```bash
sudo grep 'Failed password' /var/log/remote/172.16.77.10/syslog.log | grep -F '192.168.50.10' | tail -n 5
```

![Authentication events](../../images/08-centralized-syslog/debian-centralized-ssh-authentication.png)

The recorded timeline on December 1, 2026 was:

| UTC | Source | Event | Source port |
|---|---|---|---|
| 16:35:42 | OPNsense | Blocked SSH SYN | 51572 |
| 17:09:36 | OPNsense | Netcat test permitted | 32792 |
| 17:14:06 | OPNsense | SSH connection permitted | 59158 |
| 17:14:18 | Ubuntu | First failed password | 59158 |
| 17:14:23 | Ubuntu | Second failed password | 59158 |
| 17:14:27 | Ubuntu | Third failed password | 59158 |

![Event correlation summary](../../images/08-centralized-syslog/centralized-event-correlation-summary.png)

The matching source IP, source port and chronology associate the three failed passwords with the permitted SSH connection. WAN inbound and LAN outbound pass entries describe the same connection traversing the firewall. The first failure occurred 12 seconds after the pass event; the final failure occurred 21 seconds afterward. This observation window is not necessarily the full session duration. A firewall pass does not prove authentication succeeded, and failed passwords alone do not establish malicious intent.

## Task 7 — Cleanup and verify retained infrastructure

Remove `EX08 - Allow Kali SSH Correlation` from WAN rules and apply. Under Firewall diagnostics, remove only remaining states for Kali-to-Ubuntu TCP 22 if present. Retain ICMP and NTP rules. Disable Kali's temporary management adapter.

On Kali:

```bash
ip -br addr
ip route get 172.16.77.10
nc -n -z -v -w 3 172.16.77.10 22
ping -c 4 192.168.50.1
timedatectl
```

Required: SSH blocked, WAN ping successful, NTP synchronized. Final Kali output was not supplied for this documentation; verify before declaring cleanup complete.

On Ubuntu:

```bash
logger -t EX08 "Post-cleanup syslog verification"
```

On Debian:

```bash
systemctl is-active rsyslog
sudo ss -lntp | grep ':514'
sudo grep 'Post-cleanup syslog verification' /var/log/remote/172.16.77.10/syslog.log
sudo tail -n 5 /var/log/remote/172.16.77.1/syslog.log
```

![Post-cleanup verification](../../images/08-centralized-syslog/debian-syslog-post-cleanup-verification.png)

The Ubuntu test was recorded at 18:00:25 UTC; subsequent OPNsense events at 13:01:46-05:00 correspond to 18:01:46 UTC. Retain the common time reference, forwarding configuration, collector and historical logs for later exercises.


