# Exercise 8 — Centralized Syslog & Event Correlation

Complete the [Lab Environment Setup](../../Lab%20Environment%20Setup.md). This walkthrough records the infrastructure introduced during Exercise 8 and the controlled investigation. If the infrastructure is already provisioned, perform the verification commands rather than repeating configuration.

### Editing configuration files with Nano

Whenever instructed to open a file with `sudo nano`, enter the command in the terminal, use the arrow keys to navigate, and make only the specified edits. A leading `#` comments out a configuration line. To save, press **Ctrl+O**, then **Enter** to confirm the filename. Press **Ctrl+X** to exit. Do not type the Markdown code fences into configuration files.

### Temporary OPNsense management access

Use this procedure whenever a later task requests GUI access:

1. Shut down Kali normally. In VirtualBox Manager select `VM_Kali` → **Settings → Network → Adapter 2**.
2. Check **Enable Network Adapter**, choose **Internal Network** under Attached to, and select `PFSense Network` as the name. Leave Adapter 1 on `Lab-External`. Ensure Cable Connected is checked if shown. Save and start Kali.
3. Open a Kali terminal and run:

   ```bash
   ip -br addr
   sudo ip route replace 172.16.77.1/32 dev eth1
   ip route get 172.16.77.1
   ```

   **Command explanation:**

   - `ip -br addr` — Displays interface addresses in brief format. Confirm the second interface has a LAN address; substitute its actual name for `eth1` if different.
   - `ip route replace` — Adds or replaces a route. The `/32` prefix targets only the management IP; `dev eth1` selects the LAN interface.
   - `ip route get` — Displays the route the kernel would select for the specified destination.

4. Open Kali's browser, enter `https://172.16.77.1`, verify the address if the lab's self-signed certificate warning appears, and sign in using the OPNsense administrator credentials established during setup.

When instructed to remove management access, shut down Kali, return to **Settings → Network → Adapter 2**, uncheck **Enable Network Adapter**, save and start Kali. Verify that `ip -br addr` shows only the external interface and loopback and that `ip route get 172.16.77.10` uses `192.168.50.1` via `eth0`. A temporary LAN connection bypasses the WAN policy and must not remain enabled during security tests.

## Task 1 — Establish a common time reference

### 1.1 Inspect the current clocks

On Debian, Ubuntu and Kali, open a terminal on each VM and run:

```bash
timedatectl
date -Is
```

On the OPNsense console, select **8) Shell** and run:

```sh
date
date -u
```

**Command explanation:**

- `timedatectl` — Displays the system clock, time zone and synchronization status.
- `date -Is` — Displays time in ISO 8601 format with seconds and a time zone offset.
- `date` — Displays the local system time.
- `date -u` — Displays time in UTC.

Compare the displayed times and offsets across the four systems. The original clocks differed substantially; do not correlate historical events until their time references are understood.

![Debian baseline](<../../images/08-centralized-syslog/debian-syslog-baseline.png>)
![Ubuntu baseline 1](<../../images/08-centralized-syslog/ubuntu-syslog-baseline(1).png>)
![Ubuntu baseline 2](<../../images/08-centralized-syslog/ubuntu-syslog-baseline(2).png>)
![OPNsense baseline](<../../images/08-centralized-syslog/opnsense-syslog-time-baseline.png>)
![Kali baseline](<../../images/08-centralized-syslog/kali-syslog-time-baseline.png>)

### 1.2 Configure OPNsense as the internal NTP server

Enable temporary management access using the procedure above. In the OPNsense GUI:

1. Expand **Services → Network Time → General**.
2. Retain the four existing pool entries. For each entry, check **Do not use** and clear **Prefer**.
3. Set the remaining fields as follows:

   | Field | Value |
   |---|---|
   | Orphan mode | 12 |
   | Interfaces | All |
   | Client mode | Unchecked |

4. Click **Save**. Apply changes if prompted.

This configuration allows the isolated firewall to provide a common time reference without contacting external NTP servers.

![NTP configuration](<../../images/08-centralized-syslog/opnsense-ntp-server-configuration.png>)

On the OPNsense console, select **8) Shell** and run:

```sh
pgrep -lf ntpd
sockstat -4 -l | grep ':123'
grep -E 'orphan|server|pool' /var/etc/ntpd.conf
ntpq -pn
ntpq -c rv
```

**Command explanation:**

- `pgrep -lf ntpd` — Finds the NTP daemon; `-l` displays names and `-f` matches full command lines (FreeBSD).
- `sockstat -4 -l` — Lists IPv4 listening sockets; `grep ':123'` filters for NTP port 123.
- `grep -E` — Uses extended regular expressions; `|` inside the quoted expression matches any of the listed terms.
- `ntpq -pn` — Displays NTP peers (`-p`) using numeric addresses (`-n`).
- `ntpq -c rv` — Requests NTP system variables using the `rv` command.

**Expected results:** Confirm UDP 123, `tos orphan 12`, and pool entries marked `noselect`. Pool DNS failures are expected without internet access.

![NTP service](<../../images/08-centralized-syslog/opnsense-ntp-service-verification.png>)
![Orphan mode](<../../images/08-centralized-syslog/opnsense-ntp-orphan-mode-verification.png>)

### 1.3 Correct the firewall clock if necessary

If the firewall clock is incorrect, open PowerShell on the Windows host (not inside a VM) and obtain current UTC:

```powershell
(Get-Date).ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss")
```

**Command explanation:**

- `Get-Date` — Retrieves the Windows host's current time.
- `.ToUniversalTime()` — Converts the time to UTC.
- `.ToString(...)` — Formats the result for reading.

1. In the OPNsense GUI, return to **Services → Network Time → General** and use the service stop control. If the service controls are not displayed there, use the NTP service entry in the Dashboard's Services widget.
2. On the OPNsense console, select **8) Shell**. Use the following command format, replacing the placeholder with the current UTC obtained above:

   ```sh
   date -u YYYYMMDDHHMM.SS
   ```

   **Command explanation:**

   - `date -u` — Sets the clock using UTC when supplied with a date argument.
   - `YYYYMMDDHHMM.SS` — Four-digit year, month, day, hour, minute, then a period and seconds. For example, December 1, 2026 at 16:00:00 UTC would be `202612011600.00`. Do not use this historical example as the current time.

3. Return to the GUI and start NTP using the same service controls.
4. Wait for orphan mode to settle. From the console run:

   ```sh
   date -u
   ntpq -c rv
   ```

   Verify stratum 12 and normal leap status (`leap_none` or `leap=00`). A restart can reset the waiting period; do not repeatedly restart while waiting. If the service reports stratum 16 or an unsynchronized state, allow several minutes and check again before proceeding.

![Clock correction](<../../images/08-centralized-syslog/opnsense-ntp-clock-correction.png>)

This supplies a common reference, not independently verified UTC accuracy. In the GUI navigate to **System → Settings → General**, locate **Time zone**, select `Etc/UTC`, and save. Time zone changes affect display, not the underlying UTC instant.

### 1.4 Configure Ubuntu — chrony

On Ubuntu, open a terminal and inspect the installed time service:

```bash
systemctl status chrony --no-pager
chronyc sources -v
chronyc tracking
```

**Command explanation:**

- `systemctl status chrony --no-pager` — Displays service status without opening a scrollable pager.
- `chronyc sources -v` — Displays time sources with a detailed status legend.
- `chronyc tracking` — Displays synchronization status, stratum and clock offset.

![Chrony baseline 1](<../../images/08-centralized-syslog/ubuntu-chrony-baseline(1).png>)
![Chrony baseline 2](<../../images/08-centralized-syslog/ubuntu-chrony-baseline(2).png>)

Open the chrony configuration:

```bash
sudo nano /etc/chrony/chrony.conf
```

**Command explanation:**

- `sudo` — Runs a command with administrative privileges.
- `nano` — Opens the specified file in a terminal text editor.

Locate the two `sourcedir` directives and add `#` at the beginning of each. Add the internal server directive so the relevant lines read:

```text
#sourcedir /run/chrony-dhcp
#sourcedir /etc/chrony/sources.d
server 172.16.77.1 iburst
```

**Configuration explanation:**

- `sourcedir` — Loads additional time sources; commenting out these directives prevents those directories from supplying sources.
- `server 172.16.77.1` — Uses the OPNsense LAN address as the time source.
- `iburst` — Accelerates initial sampling.

Preserve the other settings, including `makestep 1 3`. Save with **Ctrl+O**, **Enter**, then exit with **Ctrl+X**. Restart and verify:

```bash
sudo systemctl restart chrony
chronyc sources -v
chronyc tracking
timedatectl
```

**Command explanation:**

- `systemctl restart chrony` — Restarts chrony so it loads the edited configuration.

Confirm `^*` for OPNsense, source stratum 12, client stratum 13, and normal leap status. Ubuntu already used UTC.

### 1.5 Configure Debian and Kali — systemd-timesyncd

On Debian and Kali, run the following separately to confirm the installed client:

```bash
systemctl list-unit-files | grep -Ei 'chrony|ntp|timesync'
```

**Command explanation:**

- `systemctl list-unit-files` — Lists installed systemd unit files and their enablement states.
- `grep -Ei` — Filters using extended regular expressions (`-E`) without case sensitivity (`-i`).

Confirm `systemd-timesyncd.service` is available. If missing, install it during the temporary NAT provisioning described in the lab setup before returning to isolation. Do not run multiple competing time clients.

On Debian, open:

```bash
sudo nano /etc/systemd/timesyncd.conf
```

Locate the existing `[Time]` section. Uncomment or replace the `NTP` and `FallbackNTP` lines (do not create a second section):

```ini
[Time]
NTP=172.16.77.1
FallbackNTP=
```

Save and exit Nano using **Ctrl+O**, **Enter**, **Ctrl+X**.

**Configuration explanation:**

- `NTP=172.16.77.1` — Selects the firewall's LAN address as Debian's time source.
- `FallbackNTP=` — Clears the configured fallback server list.

### 1.6 Permit Kali to reach the NTP server

With temporary management access enabled, open the OPNsense GUI and navigate to **Firewall → Rules → WAN**. If the interface uses the newer rules editor, select WAN in the interface field. Click **+ Add** to create a rule above any conflicting explicit block rule.

| Field | Value |
|---|---|
| Action | Pass |
| Enabled / Quick (if displayed) | Checked |
| Interface | WAN |
| Direction | In |
| TCP/IP version | IPv4 |
| Protocol | UDP |
| Source | Single host `192.168.50.10/32` |
| Source port | Any |
| Destination | WAN address |
| Destination port | NTP (123), both ends if a range is shown |
| Log | Checked |
| State type | Keep state |
| Gateway | Default / None |
| Description | Allow Kali NTP Synchronization |

Leave inversion unchecked and unrelated settings at their defaults. Click **Save**, then **Apply changes**. The rule allows NTP traffic to the firewall itself, not general access to the LAN.

![NTP rule 1](<../../images/08-centralized-syslog/opnsense-ntp-allow-rule(1).png>)
![NTP rule 2](<../../images/08-centralized-syslog/opnsense-ntp-allow-rule(2).png>)

On Kali, open a terminal and run:

```bash
sudo nano /etc/systemd/timesyncd.conf
```

In the existing `[Time]` section, set the following values:

```ini
[Time]
NTP=192.168.50.1
FallbackNTP=
```

Save and exit Nano. Kali uses the WAN address because it resides on the external network. Remove temporary management access before testing Kali's NTP connectivity.

### 1.7 Start and verify the Linux time clients

On Debian and Kali, run the following commands separately:

```bash
sudo systemctl enable --now systemd-timesyncd
sudo systemctl restart systemd-timesyncd
sudo timedatectl set-timezone UTC
timedatectl timesync-status
timedatectl
```

**Command explanation:**

- `systemctl enable --now` — Enables the service at boot and starts it immediately.
- `systemctl restart` — Reloads the edited configuration by restarting the service.
- `timedatectl set-timezone UTC` — Sets the local display time zone to UTC.
- `timedatectl timesync-status` — Displays the current NTP server and synchronization details.

Verify the intended server, stratum 12, normal leap status and `System clock synchronized: yes`. If needed, allow time for synchronization and repeat the status commands. To check the firewall evidence, temporarily restore GUI access, navigate to **Firewall → Log Files → Live View**, and filter for WAN, source `192.168.50.10` and destination port `123`. Look for pass events; remove management access again afterward. After reboot allow time for resynchronization; persistent configuration does not guarantee immediate synchronization.

## Task 2 — Configure the centralized receiver

### 2.1 Verify or install rsyslog

On Debian, check whether rsyslog is installed using the commands below. If it is missing, follow the temporary NAT package-provisioning procedure in the [lab setup](../../Lab%20Environment%20Setup.md). While temporary NAT connectivity is available, run:

```bash
sudo apt update
sudo apt install rsyslog
```

**Command explanation:**

- `apt update` — Refreshes the package index.
- `apt install rsyslog` — Installs the logging daemon; confirm the installation if prompted.

Shut down Debian and remove temporary NAT, restoring its original Internal Network configuration and routing/DNS as described in the lab setup. Do not perform the exercise with internet connectivity enabled. The documented installation was rsyslog 8.2504.0.

On Debian, verify installation:

```bash
rsyslogd -v
systemctl status rsyslog --no-pager
```

**Command explanation:**

- `rsyslogd -v` — Displays the installed rsyslog version.

![Installation](<../../images/08-centralized-syslog/debian-rsyslog-installation-verification.png>)

### 2.2 Verify isolation after removing temporary NAT

On Debian:

```bash
ip -br addr
ip route
cat /etc/resolv.conf
systemctl is-active rsyslog
timedatectl
```

**Command explanation:**

- `ip route` — Displays the routing table.
- `cat /etc/resolv.conf` — Displays resolver configuration.
- `systemctl is-active rsyslog` — Reports whether the service is running.

Confirm Debian has its original LAN address `172.16.77.11`, no temporary NAT interface or internet default route, and an active logging service.

![Isolation restored](<../../images/08-centralized-syslog/debian-rsyslog-isolation-restored.png>)

### 2.3 Configure the remote receiver

On Debian, inspect the existing configuration before making changes:

```bash
sudo cat /etc/rsyslog.conf
sudo ls -l /etc/rsyslog.d/
sudo ss -lntup | grep ':514'
```

**Command explanation:**

- `cat` — Displays the contents of a file.
- `ls -l` — Lists directory entries with permissions and other details.
- `ss -lntup` — Lists listening (`-l`) TCP (`-t`) and UDP (`-u`) sockets numerically (`-n`) with process information (`-p`).
- `grep ':514'` — Filters output for the syslog port.

The default TCP listener was disabled and the include directive active. Confirm there is no existing conflicting listener or receiver configuration. No matching socket output is expected at this stage if the receiver is not yet configured.

Create the receiver configuration by opening a new file:

```bash
sudo nano /etc/rsyslog.d/10-remote-receiver.conf
```

Enter the following configuration exactly:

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

Save and exit Nano.

**Configuration explanation:**

- `module(load="imtcp")` — Loads the TCP input module.
- `template` — Groups remote logs by observed sender IP in `/var/log/remote/`.
- `ruleset` — Writes remote messages separately from local logs using the template.
- `input` — Binds the TCP listener to `172.16.77.11:514` and assigns incoming messages to the dedicated ruleset.

Binding to the LAN address is not sender authentication.

![Receiver configuration](<../../images/08-centralized-syslog/debian-rsyslog-receiver-configuration.png>)

### 2.4 Validate and start the receiver

On Debian, run the first command and check that validation succeeds before running the remaining commands:

```bash
sudo rsyslogd -N1
sudo systemctl restart rsyslog
systemctl status rsyslog --no-pager
sudo ss -lntp | grep ':514'
```

**Command explanation:**

- `rsyslogd -N1` — Validates configuration without starting a second daemon.
- `systemctl restart rsyslog` — Restarts the service to load the receiver configuration.
- `ss -lntp` — Lists listening TCP sockets with numeric addresses and process details.

Restart only after validation succeeds. Confirm TCP 514 is listening on `172.16.77.11`.

![Listener](<../../images/08-centralized-syslog/debian-rsyslog-listener-verification.png>)

Before proceeding, complete [Section 6.1 — Configure rsyslog startup ordering](../../Lab%20Environment%20Setup.md#61-configure-rsyslog-startup-ordering) to ensure the centralized logging service starts after network initialization. Perform the documented reboot and service verification before continuing.

## Task 3 — Configure and verify forwarding

### 3.1 Configure Ubuntu forwarding

On Ubuntu, open a terminal and test connectivity to the Debian receiver:

```bash
nc -z -v -w 3 172.16.77.11 514
```

**Command explanation:**

- `nc` — Netcat, used here to test TCP connectivity.
- `-z` — Checks the port without sending application data.
- `-v` — Displays connection details.
- `-w 3` — Sets a three-second timeout.

Proceed only if the connection succeeds. Open the forwarding configuration:

```bash
sudo nano /etc/rsyslog.d/90-remote-forwarding.conf
```

Add:

```text
*.* @@172.16.77.11:514
```

**Configuration explanation:**

- `*.*` — Selects all facilities and severities.
- `@@` — Selects TCP rather than UDP.
- `172.16.77.11:514` — Specifies the collector address and port.

Local logging remains intact. Save and exit Nano. On Ubuntu, validate the configuration before restarting the service, then generate a test message:

```bash
sudo rsyslogd -N1
sudo systemctl restart rsyslog
systemctl is-active rsyslog
logger -t EX08 "Centralized syslog forwarding test from Ubuntu"
```

**Command explanation:**

- `logger -t EX08` — Creates a local syslog message tagged `EX08` so it can be identified in the collector logs.

### 3.2 Verify Ubuntu log ingestion

On Debian, open a terminal:

```bash
sudo ls -R /var/log/remote/
sudo tail -n 10 /var/log/remote/172.16.77.10/syslog.log
```

**Command explanation:**

- `ls -R` — Lists directories recursively.
- `tail -n 10` — Shows the last ten lines of the specified file.

Confirm the test message appears under Ubuntu's sender address (`172.16.77.10`).

![Ubuntu ingestion](<../../images/08-centralized-syslog/debian-ubuntu-syslog-ingestion.png>)

### 3.3 Configure OPNsense forwarding

Restore temporary management access. In the OPNsense GUI:

1. Navigate to **System → Settings → Logging → Remote** (the Remote tab may be labelled **Remote Logging** or **Remote Targets**).
2. Click **+ Add** to create a remote destination.
3. Configure the fields below:

   | Field | Value |
   |---|---|
   | Enabled | Checked |
   | Transport | TCP(4) |
   | Hostname | 172.16.77.11 |
   | Port | 514 |
   | RFC5424 | Checked |
   | Duplicate suppression | Unchecked |
   | Applications / Levels / Facilities | Clear all selections |
   | Description | Centralized Syslog Collector |

4. Retain local logging. Click **Save**, then **Apply**.

![OPNsense forwarding](<../../images/08-centralized-syslog/opnsense-syslog-forwarding-configuration.png>)

Selecting all known applications instead of clearing the filter excluded the custom EX08 tag in the original test. RFC5424 preserves explicit time zone offsets; a timestamp at `11:20:14-05:00` is equivalent to `16:20:14+00:00`.

On OPNsense:

```sh
logger -p user.notice -t EX08 "RFC5424 centralized syslog test"
```

**Command explanation:**

- `logger -p user.notice` — Sets the facility to `user` and severity to `notice`.
- `-t EX08` — Tags the message for identification.

### 3.4 Verify OPNsense log ingestion

On Debian:

```bash
sudo ls -R /var/log/remote/
sudo grep 'EX08' /var/log/remote/172.16.77.1/syslog.log
sudo tail -n 5 /var/log/remote/172.16.77.1/syslog.log
```

**Command explanation:**

- `grep 'EX08'` — Displays lines containing the exercise tag.

Confirm the tagged message appears in the firewall's sender directory (`172.16.77.1`).

![OPNsense test and offsets](<../../images/08-centralized-syslog/debian-opnsense-syslog-test.png>)

The collector now receives both sources. TCP does not provide encryption or sender authentication; this configuration also lacks persistent forwarding queues and dedicated remote-log rotation.

## Task 4 — Identify denied SSH traffic

### 4.1 Generate a denied connection

Remove temporary management access using the procedure at the beginning of this walkthrough. On Kali, open a terminal:

```bash
ip -br addr
ip route get 172.16.77.10
timedatectl
date -u
nc -z -v -w 3 172.16.77.10 22
```

Confirm the route uses `192.168.50.1` via `eth0` and SSH times out. Record the UTC time of the test.

### 4.2 Locate the firewall denial

On Debian:

```bash
sudo grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '192.168.50.10,172.16.77.10' | tail -n 5
```

**Command explanation:**

- `grep 'filterlog'` — Selects firewall packet-filter events.
- `grep -F` — Matches a literal string, including the adjacent source and destination addresses.
- `tail -n 5` — Shows the five most recent matching lines.

Identify WAN `em0`, block, inbound, TCP, destination port 22 and SYN flag `S`. Repeated SYNs with matching source ports and sequence numbers are retransmissions, not password attempts.

![Firewall denial](<../../images/08-centralized-syslog/debian-centralized-firewall-denial.png>)

## Task 5 — Generate permitted SSH and failed authentication events

### 5.1 Create a temporary SSH exception

Restore temporary management access. In OPNsense, navigate to **Firewall → Rules → WAN**, click **+ Add**, and place the rule above any conflicting explicit block rule.

| Field | Value |
|---|---|
| Action | Pass |
| Enabled / Quick (if displayed) | Checked |
| Interface | WAN |
| Direction | In |
| TCP/IP version | IPv4 |
| Protocol | TCP |
| Source | Single host `192.168.50.10/32` |
| Source port | Any |
| Destination | Single host `172.16.77.10/32` |
| Destination port | SSH (22), both ends if a range is shown |
| Log | Checked |
| State type | Keep state |
| Gateway | Default / None |
| Description | EX08 - Allow Kali SSH Correlation |

Leave inversion unchecked and unrelated settings at defaults. Click **Save**, then **Apply changes**. Remove temporary management access again.

### 5.2 Verify permitted SSH connectivity

On Kali:

```bash
ip route get 172.16.77.10
nc -n -z -v -w 3 172.16.77.10 22
```

**Command explanation:**

- `nc -n` — Suppresses DNS lookups so the connection test uses numeric addresses.

Confirm the WAN route and open SSH port.

![SSH connectivity](<../../images/08-centralized-syslog/kali-ssh-correlation-connectivity.png>)

### 5.3 Generate failed authentication events

On Kali:

```bash
date -u
ssh ubuntu@172.16.77.10
```

**Command explanation:**

- `ssh ubuntu@172.16.77.10` — Opens an SSH connection to Ubuntu using the lab account `ubuntu`.

If prompted to trust a new host key, verify its fingerprint first. For an ED25519 key, run the following on Ubuntu's console:

```bash
sudo ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub
```

**Command explanation:**

- `ssh-keygen -l` — Displays the fingerprint of a key.
- `-f` — Specifies the public key file. If the prompt shows a different key type, inspect the corresponding host public key instead.

Compare the fingerprint with Kali's prompt. Accept only if they match. At the password prompt, enter an incorrect password three times, pressing Enter after each attempt. Password characters are not displayed. Do not enter the correct password. The expected result is authentication failure; if the client remains connected, press **Ctrl+C** to end the attempt. The collector evidence in Task 6 verifies the failed attempts.

## Task 6 — Correlate events and reconstruct the timeline

### 6.1 Identify permitted firewall traffic

On Debian:

```bash
sudo grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '192.168.50.10,172.16.77.10' | tail -n 5
```

Identify the pass events for TCP port 22, noting the timestamp, source IP and source port. Distinguish the Netcat connectivity test from the subsequent SSH connection.

![Firewall pass events](<../../images/08-centralized-syslog/debian-centralized-firewall-allowed.png>)

### 6.2 Identify failed authentication events

On Debian:

```bash
sudo grep 'Failed password' /var/log/remote/172.16.77.10/syslog.log | grep -F '192.168.50.10' | tail -n 5
```

**Command explanation:**

- `grep 'Failed password'` — Selects SSH password authentication failures from Ubuntu's forwarded logs.
- `grep -F '192.168.50.10'` — Restricts results to lines containing Kali's external IP.

Identify the username, source IP, source port and timestamps of the three failures.

![Authentication events](<../../images/08-centralized-syslog/debian-centralized-ssh-authentication.png>)

### 6.3 Reconstruct the timeline

Convert timestamps with explicit offsets to UTC before comparing them. Match the source IP and source port in the firewall pass event to the authentication records, then arrange the events chronologically. Record your own timestamps and ports; they will differ from the example below.

The recorded timeline on December 1, 2026 was:

| UTC | Source | Event | Source port |
|---|---|---|---|
| 16:35:42 | OPNsense | Blocked SSH SYN | 51572 |
| 17:09:36 | OPNsense | Netcat test permitted | 32792 |
| 17:14:06 | OPNsense | SSH connection permitted | 59158 |
| 17:14:18 | Ubuntu | First failed password | 59158 |
| 17:14:23 | Ubuntu | Second failed password | 59158 |
| 17:14:27 | Ubuntu | Third failed password | 59158 |

![Event correlation summary](<../../images/08-centralized-syslog/centralized-event-correlation-summary.png>)

The matching source IP, source port and chronology associate the three failed passwords with the permitted SSH connection. WAN inbound and LAN outbound pass entries describe the same connection traversing the firewall. The first failure occurred 12 seconds after the pass event; the final failure occurred 21 seconds afterward. This observation window is not necessarily the full session duration. A firewall pass does not prove authentication succeeded, and failed passwords alone do not establish malicious intent.

## Task 7 — Cleanup and verify retained infrastructure

### 7.1 Remove the temporary firewall exception

1. Restore temporary management access and open **Firewall → Rules → WAN**.
2. Locate `EX08 - Allow Kali SSH Correlation` by its description. Click its delete (trash) control, confirm the deletion if prompted, and click **Apply changes**.
3. Navigate to **Firewall → Diagnostics → States** (the state table). Filter for Kali's external IP `192.168.50.10` and inspect matching entries. Remove only remaining states for TCP connections to `172.16.77.10:22`, if present. Do not reset the entire state table.
4. Retain the existing ICMP and NTP rules. Remove temporary management access using the procedure at the beginning of the walkthrough.

### 7.2 Verify baseline isolation

On Kali:

```bash
ip -br addr
ip route get 172.16.77.10
nc -n -z -v -w 3 172.16.77.10 22
ping -c 4 192.168.50.1
timedatectl
```

**Command explanation:**

- `ping -c 4` — Sends four ICMP echo requests to verify WAN connectivity.

Required: SSH blocked, WAN ping successful, NTP synchronized. Final Kali output was not supplied for this documentation; verify before declaring cleanup complete.

### 7.3 Verify retained centralized logging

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

![Post-cleanup verification](<../../images/08-centralized-syslog/debian-syslog-post-cleanup-verification.png>)

The Ubuntu test was recorded at 18:00:25 UTC; subsequent OPNsense events at 13:01:46-05:00 correspond to 18:01:46 UTC. Retain the common time reference, forwarding configuration, collector and historical logs for later exercises.


