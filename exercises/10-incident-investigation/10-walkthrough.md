# Exercise 10 — Simulated Security Incident Investigation

Complete the [Lab Environment Setup](../../Lab%20Environment%20Setup.md) and review the [prerequisite knowledge](10-prerequisite-knowledge.md) before beginning. This exercise brings together the previous nine exercises and introduces Windows endpoint telemetry and incident investigation.

The incident simulator is a benign C# application. It creates clearly identified training files and non-executing registry markers, launches a harmless child process, and sends one fixed HTTP request to Kali. It does not establish functional persistence, retrieve or execute remote instructions, collect credentials, or transmit files. Perform all simulation and investigation activities exclusively within the isolated lab.

## Before you begin

| System | Address | Role |
|---|---|---|
| OPNsense WAN | `192.168.50.1/24` | External network interface |
| OPNsense LAN | `172.16.77.1/24` | Internal gateway and time source |
| Kali | `192.168.50.10/24` | Simulated external HTTP endpoint |
| Ubuntu | `172.16.77.10/24` | Internal application server |
| Debian | `172.16.77.11/24` | Centralized syslog collector |
| Windows 11 | `172.16.77.12/24` | Monitored endpoint |

![Final lab network architecture](../../images/10-incident-investigation/final_network_architecture.png)

Windows joins the existing internal network. Traffic from Windows to Kali traverses OPNsense; the firewall records policy decisions and Suricata inspects traffic crossing WAN. Debian receives the firewall and IDS logs. Windows records endpoint events locally in Sysmon, while Kali records HTTP requests locally.

- Use only VirtualBox Internal Networks during simulation. Do not connect these VMs to a production, home, or public network.
- The logical internal segment is called Lab-Internal. Use the actual VirtualBox network name shared by OPNsense LAN, Ubuntu, and Debian (`PFSense Network` in the original setup, or `OPNsense Network` if renamed). The Windows adapter must use the same name.
- Use the OPNsense console for shell commands (select **8) Shell**). Linux commands run in the indicated VM's terminal. Windows commands run in PowerShell.
- When using Nano, save with **Ctrl+O**, press **Enter**, then exit with **Ctrl+X**. In the FreeBSD `ee` editor, press **Esc**, select **leave editor**, and confirm saving changes.
- In OPNsense, **Save does not necessarily apply a change**. Always click **Apply** or **Apply changes** after saving a configuration, then verify the effective configuration or service status before troubleshooting.
- Take snapshots before changing the environment. Keep existing security controls enabled and do not clear historical logs.

## Task 1 — Lab Environment Preparation

### 1.1 Verify the existing network

Start OPNsense, Ubuntu, Debian, and Kali. Allow services to finish starting.

On Ubuntu, Debian, and Kali, run:

```bash
ip -br addr
ip route
date -u
```

**Command explanation:**

- `ip -br addr` — Displays interfaces and addresses in brief format.
- `ip route` — Displays the IPv4 routing table.
- `date -u` — Displays the system's UTC time.

Ubuntu and Debian should have their reserved LAN addresses and a route to the external subnet via `172.16.77.1`. Kali should have its static external address and a route to the internal subnet via `192.168.50.1`.

On OPNsense, select **8) Shell**:

```sh
ifconfig -l
netstat -rn -f inet
date -u
```

**Command explanation:**

- `ifconfig -l` — Lists network interfaces.
- `netstat -rn -f inet` — Displays the numeric IPv4 routing table.

Confirm that the final lab has no internet default route on OPNsense and no temporary NAT interface.

On Kali:

```bash
ping -c 4 192.168.50.1
ping -c 4 172.16.77.10
```

**Expected results:** The OPNsense WAN ping succeeds under the original ICMP exception. Direct access initiated from Kali to protected Ubuntu remains blocked. Kali must not have an active second LAN adapter.

### 1.2 Verify the common time reference

The time infrastructure configured in Exercise 8 should be retained. Check each Linux VM:

```bash
timedatectl
date -u
```

On Ubuntu, which uses chrony:

```bash
chronyc sources -v
chronyc tracking
```

On OPNsense:

```sh
ntpq -pn
ntpq -c rv
date -u
```

**Output interpretation:**

- `timedatectl` — Check time zone and synchronization status.
- `chronyc sources -v` — Look for the selected source (`^*`), OPNsense.
- `chronyc tracking` — Check the reference source and offset.
- `ntpq -pn` — Lists NTP associations.
- `ntpq -c rv` — Displays the NTP server's status; the isolated server uses orphan stratum 12.

Compare UTC across the VMs. If a VM was saved or the host slept for an extended period, restart the guests normally and recheck. If needed, follow Task 1 of [Exercise 8](../08-centralized-syslog/08-walkthrough.md) to re-establish the common time reference. Do not proceed with significantly mismatched clocks.

### 1.3 Verify centralized syslog

On Debian:

```bash
systemctl is-active rsyslog
sudo ss -lntp | grep ':514'
sudo ls -R /var/log/remote/
sudo tail -n 5 /var/log/remote/172.16.77.1/syslog.log
```

**Command explanation:**

- `ss -lntp` — Displays listening TCP sockets, numeric addresses, and process details.
- `grep` — Filters matching output.
- `ls -R` — Lists directory contents recursively.
- `tail -n 5` — Shows the last five lines of a file.

Confirm rsyslog is active and listening at `172.16.77.11:514`. The sender-specific directories should include OPNsense and Ubuntu. If needed, restore the receiver and forwarding using Tasks 2–3 of Exercise 8.

On OPNsense, generate a clearly identifiable test message:

```sh
logger -p user.notice -t EX10 "Centralized syslog baseline verification"
```

On Debian:

```bash
sudo grep -F 'Centralized syslog baseline verification' /var/log/remote/172.16.77.1/syslog.log | tail -n 3
```

**Command explanation:**

- `logger -p user.notice -t EX10` — Creates a syslog entry with a specified facility, severity, and tag.
- `grep -F` — Searches for literal text rather than a regular expression.
- `|` — Passes output from one command to the next.

Confirm the current test message appears on Debian.

## Task 2 — Windows Endpoint Provisioning

### 2.1 Create the Windows 11 VM

1. Download appropriately licensed Windows 11 x64 installation media from Microsoft. The documented lab used [Windows 11 Enterprise evaluation media](https://www.microsoft.com/en-us/evalcenter/download-windows-11-enterprise). Observe the evaluation and activation requirements.
2. In VirtualBox Manager, click **New**. Enter a name such as `VM_Windows11` and select the ISO.
3. Select Windows 11 (64-bit). If installing manually, select **Skip Unattended Installation**.
4. Allocate resources appropriate to your host. A suggested starting point is 4–8 GB RAM, two or more virtual CPUs, and a dynamically allocated disk of at least 64 GB. Windows 11 requires suitable virtual EFI, Secure Boot and TPM 2.0 support; keep the required security features enabled.
5. In **Settings → Storage**, confirm the ISO is attached to the virtual optical drive.
6. Complete Windows Setup, selecting the virtual disk as the installation destination. Complete the region, keyboard, account and privacy prompts. Use a dedicated lab identity; do not reuse personal or organizational credentials. Where temporary connectivity is required for setup or updates, use a clean VM with a single NAT adapter and do not connect it to the other lab networks simultaneously.
7. Once the desktop is available, install appropriate Windows updates. Shut down the VM and detach the installation ISO when no longer needed.

![Windows initial installation](../../images/10-incident-investigation/windows-initial-installation-verification.png)

### 2.2 Optional — VirtualBox Guest Additions

Guest Additions makes working with the VM more comfortable.

1. With the clean Windows VM running, select **Devices → Insert Guest Additions CD image** from its VirtualBox window.
2. Open **File Explorer → This PC**, open the Guest Additions optical drive, and run `VBoxWindowsAdditions.exe` as administrator.
3. Follow the installer and restart Windows when requested.
4. If needed for provisioning only, enable **Devices → Shared Clipboard → Bidirectional** to copy commands into PowerShell. Disable shared clipboard, drag and drop, and shared folders before running the simulation. They are not required for the exercise.

### 2.3 Install the required monitoring tools

While the Windows VM is still clean and temporarily able to retrieve software, obtain the following from Microsoft:

- [Sysmon (Sysinternals)](https://learn.microsoft.com/en-us/sysinternals/downloads/sysmon) — Required for all participants.
- [.NET 10 SDK (Windows x64)](https://dotnet.microsoft.com/download/dotnet/10.0) — Required only if developing and building the simulator from source.

If using the optional precompiled simulator, obtain the release ZIP and the published checksum using the host or clean provisioning environment. See [Simulator Documentation](simulation/README.md). Do not execute the simulator until the final isolated network and monitoring are ready.

Extract the Sysmon ZIP to a new directory named `C:\Tools\Sysmon`. You can do this in File Explorer by right-clicking the ZIP, selecting **Extract All**, and entering that destination. Confirm `Sysmon64.exe` is present. Before executing it, verify its Authenticode signature from PowerShell:

```powershell
cd C:\Tools\Sysmon
Get-AuthenticodeSignature .\Sysmon64.exe | Select-Object Status,SignerCertificate
(Get-AuthenticodeSignature .\Sysmon64.exe).SignerCertificate.Subject
```

The result should show a valid Microsoft signature.

![Sysmon download, extraction and Authenticode signature verification](../../images/10-incident-investigation/windows-endpoint-telemetry-architecture.png)

If building from source, run the downloaded Microsoft .NET SDK installer and follow the prompts. Keep the required runtime and SDK updates current before disconnecting the VM.

### 2.4 Capture the Windows security baseline

Open **Start → Windows Security** and verify that Virus & threat protection and Firewall & network protection are enabled. Do not disable Defender or the Windows firewall.

Open PowerShell as administrator: search for **PowerShell** in Start, right-click it, and select **Run as administrator**. Approve the UAC prompt.

```powershell
Get-MpComputerStatus | Select-Object AntivirusEnabled,RealTimeProtectionEnabled,AntivirusSignatureLastUpdated
Get-NetFirewallProfile | Select-Object Name,Enabled
```

**Command explanation:**

- `Get-MpComputerStatus` — Displays Microsoft Defender status.
- `Get-NetFirewallProfile` — Displays Domain, Private and Public firewall profiles.
- `Select-Object` — Limits output to the listed properties.

**Expected results:** Defender and real-time protection are enabled, and firewall profiles report `True`.

![Windows security baseline](../../images/10-incident-investigation/windows-native-security-baseline.png)

### 2.5 Create the Sysmon configuration

On Windows, open an administrative PowerShell window:

```powershell
cd C:\Tools\Sysmon
ls
.\Sysmon64.exe -s
```

**Command explanation:**

- `cd` — Changes the working directory.
- `ls` — Lists files in the current directory.
- `.\Sysmon64.exe -s` — Displays the supported configuration schema.

The documented installation used Sysmon 15.31 and schema version 4.91. If your version differs, verify that it supports the configuration below.

![Sysmon schema verification](../../images/10-incident-investigation/windows-sysmon-schema-verification.png)

Open a new configuration file with Notepad:

```powershell
notepad C:\Tools\Sysmon\sysmon-config.xml
```

When asked whether to create the file, select **Yes**. Enter the following:

```xml
<Sysmon schemaversion="4.91">
  <HashAlgorithms>SHA256</HashAlgorithms>
  <EventFiltering>
    <ProcessCreate onmatch="exclude" />
    <NetworkConnect onmatch="exclude" />
    <FileCreate onmatch="exclude" />
    <RegistryEvent onmatch="exclude" />
    <DnsQuery onmatch="exclude" />
  </EventFiltering>
</Sysmon>
```

Select **File → Save**. If using Save As, select **All files** as the file type and ensure the name is `sysmon-config.xml`, not `sysmon-config.xml.txt`.

![Sysmon XML configuration](../../images/10-incident-investigation/windows-sysmon-xml-configuration.png)

Verify that the saved file is well-formed XML before installation:

```powershell
Get-Item .\sysmon-config.xml
[xml]$SysmonConfig = Get-Content .\sysmon-config.xml -Raw
$SysmonConfig.Sysmon
```

Confirm that the schema version, SHA-256 hash algorithm and event filtering are present. XML parsing checks syntax; the subsequent Sysmon installation validates the configuration against its supported schema.

![Saved Sysmon XML file and successful PowerShell parsing](../../images/10-incident-investigation/windows-sysmon-xml-validation.png)

**Configuration explanation:**

- `HashAlgorithms` — Records SHA-256 hashes for supported events.
- `onmatch="exclude"` with an empty filter — Does not exclude any events of that type.
- `ProcessCreate`, `NetworkConnect`, `FileCreate`, `RegistryEvent`, and `DnsQuery` — Enable the telemetry needed for this training exercise.

![Sysmon telemetry categories and Windows Operational event log](../../images/10-incident-investigation/windows-sysmon-event-collection.png)

Sysmon records the configured activity to a local Windows event log, which can then be queried by an investigator.

This intentionally broad configuration is suitable for a small lab. Production configurations generally require more selective filtering and log-retention planning.

### 2.6 Install Sysmon

From the same elevated PowerShell:

```powershell
.\Sysmon64.exe -accepteula -i .\sysmon-config.xml
```

**Command explanation:**

- `-accepteula` — Accepts the Sysinternals license terms. Review them before installation.
- `-i` — Installs Sysmon using the supplied XML configuration.

Confirm the installation reports that the service and driver started successfully. If Sysmon is already installed, use `-c` instead of `-i` to apply the configuration.

![Sysmon installation](../../images/10-incident-investigation/windows-sysmon-installation.png)

### 2.7 Verify the Sysmon service and configuration

```powershell
Get-Service Sysmon64
.\Sysmon64.exe -c
```

**Command explanation:**

- `Get-Service` — Displays the status of the specified Windows service.
- `-c` without a filename — Displays the active Sysmon configuration.

Confirm the service is running, SHA-256 is selected, and all five event categories are configured.

![Sysmon64 service running](../../images/10-incident-investigation/windows-sysmon-service-verification.png)
![Active Sysmon configuration](../../images/10-incident-investigation/windows-sysmon-configuration-verification.png)

### 2.8 Verify the event log and configure retention

1. Open **Start**, search for **Event Viewer**, and open it as administrator.
2. Expand **Applications and Services Logs → Microsoft → Windows → Sysmon → Operational**.
3. Right-click **Operational → Properties**.
4. Increase the **Maximum log size (KB)** to `1048576` (1 GiB), if sufficient disk space is available.
5. Retain **Overwrite events as needed (oldest events first)**. Select **Apply → OK**. Do not clear the log.

The original run used a much smaller log and older events could not be retrieved later. Increasing the log size reduces the likelihood of losing the relevant records during the exercise; it does not guarantee retention.

In PowerShell:

```powershell
Get-WinEvent -ListLog 'Microsoft-Windows-Sysmon/Operational' | Select-Object LogName,IsEnabled,RecordCount,MaximumSizeInBytes
```

**Command explanation:**

- `Get-WinEvent -ListLog` — Retrieves information about the named event log.
- `RecordCount` — Number of retained records.
- `MaximumSizeInBytes` — Configured maximum size.

![Sysmon Operational event log enabled and receiving records](../../images/10-incident-investigation/windows-sysmon-event-log-verification.png)

To confirm the expected categories are being recorded, count recent events by ID:

```powershell
Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-Sysmon/Operational';StartTime=(Get-Date).AddMinutes(-15);Id=1,3,11,12,13,22} | Group-Object Id | Sort-Object Name | Select-Object Name,Count
```

The numbers vary with endpoint activity. Registry telemetry can be particularly noisy, which is why sufficient log retention matters.

![Recent Sysmon event counts grouped by event ID](../../images/10-incident-investigation/windows-sysmon-event-count-verification.png)

### 2.9 Connect Windows to the isolated network

Shut down Windows. In VirtualBox Manager:

1. Select the Windows VM → **Settings → Network → Adapter 1**.
2. Check **Enable Network Adapter** and set **Attached to: Internal Network**.
3. Select the internal network name used by OPNsense LAN, Ubuntu and Debian.
4. Under **Advanced**, record the adapter's MAC address and confirm **Cable Connected** is checked. Keep promiscuous mode at Deny.
5. Disable all other adapters; no NAT or bridged adapter should remain.
6. Under **General → Advanced** (or the corresponding Devices menu), disable shared clipboard and drag and drop. Remove shared folders for the simulation.
7. Start Windows.

In PowerShell:

```powershell
ipconfig /all
```

**Command explanation:**

- `ipconfig /all` — Displays adapter addresses, physical (MAC) addresses, DHCP, DNS and gateway information.

The VM initially received an address from the LAN DHCP pool (the documented result was `172.16.77.140`). This is expected before creating the reservation.

### 2.10 Reserve the Windows IP address

Use a browser on the internal Windows VM to open `https://172.16.77.1`, confirm that this is the expected lab firewall, and sign in. Alternatively use the temporary Kali management-access procedure from the lab setup; remove Kali's LAN adapter before network tests.

Navigate to **Services → Dnsmasq DNS & DHCP → Hosts** and select **+ Add**.

| Setting | Value |
|---|---|
| Host | `win11-lab` |
| Domain | `lab.local` |
| IP address | `172.16.77.12` |
| Hardware / MAC address | The actual Windows VM adapter MAC |
| Client identifier | Blank |
| Aliases / CNAME records | Blank |
| Lease time | Default |
| Tag | Blank |
| Local / Ignore | Unchecked unless required by your existing DNS policy |

Save and apply. The reservation must use the MAC of the Windows adapter actually connected to the LAN.

Run on Windows:

```powershell
ipconfig /release
ipconfig /renew
ipconfig /all
```

**Command explanation:**

- `/release` — Releases the current DHCP lease.
- `/renew` — Requests a new DHCP lease.

Confirm Windows now has `172.16.77.12/24` and uses `172.16.77.1` as its gateway. If the reservation does not take effect, verify the MAC, Save/Apply, then renew or restart Windows. Do not add a static IP that conflicts with DHCP.

![Windows DHCP reservation verification](../../images/10-incident-investigation/windows-dhcp-reservation-verification.png)

### 2.11 Configure Windows time synchronization

Open elevated PowerShell:

```powershell
Set-TimeZone -Id "UTC"
```

```powershell
Set-Service -Name W32Time -StartupType Automatic
```

```powershell
Start-Service W32Time
```

```powershell
w32tm /config /manualpeerlist:"172.16.77.1,0x8" /syncfromflags:manual /update
```

```powershell
Restart-Service W32Time
```

```powershell
w32tm /resync
```

**Command explanation:**

- `Set-TimeZone -Id "UTC"` — Sets the displayed time zone to UTC.
- `Set-Service` — Configures Windows Time to start automatically.
- `Start-Service` / `Restart-Service` — Starts or restarts the time service.
- `w32tm /config` — Configures Windows Time.
- `/manualpeerlist` — Defines OPNsense as the time peer; `0x8` selects NTP client mode.
- `/syncfromflags:manual` — Uses the specified peer.
- `/update` — Applies the settings to the service.
- `/resync` — Requests synchronization.

Verify:

```powershell
w32tm /query /source
w32tm /query /status
w32tm /stripchart /computer:172.16.77.1 /dataonly /samples:5
(Get-Date).ToUniversalTime()
```

**Output interpretation:**

- `/query /source` — Identifies the time source; expect the lab firewall.
- `/query /status` — Check recent successful synchronization, source and stratum.
- `/stripchart` — Measures the time offset against OPNsense; `/samples:5` limits the test to five measurements.

A UTC display alone does not prove synchronization. Confirm the clocks are reasonably aligned before collecting evidence.

![Windows NTP source, synchronization status and measured time offset](../../images/10-incident-investigation/windows-ntp-synchronization-verification.png)

### 2.12 Verify endpoint connectivity

```powershell
ipconfig
route print -4
ping 172.16.77.1
Test-NetConnection 172.16.77.10 -Port 80
Test-NetConnection 172.16.77.11 -Port 514
Test-NetConnection 1.1.1.1 -Port 443
```

**Command explanation:**

- `route print -4` — Displays the IPv4 routing table.
- `Test-NetConnection` — Checks connectivity; `-Port` tests a TCP service.

The LAN gateway is reachable and Ubuntu's HTTP service should be available under the original LAN policy. The external HTTP service has not yet been prepared.

Confirm TCP 514 is reachable on Debian and the public-IP connectivity test fails. The failed test is a spot check, not proof of complete isolation; also verify the VirtualBox adapters and routing as described above.

![Windows isolated LAN gateway and Ubuntu HTTP connectivity](<../../images/10-incident-investigation/windows-isolated-network-connectivity-verification(1).png>)
![Debian TCP 514 reachable and public HTTPS connection unreachable](<../../images/10-incident-investigation/windows-isolated-network-connectivity-verification(2).png>)

### 2.13 Generate and verify endpoint telemetry

#### 2.13.1 Prepare a temporary test folder

From PowerShell under the lab user:

```powershell
mkdir C:\Lab\Validation
```

**Command explanation:**

- `mkdir` — Creates a directory. If it already exists, continue.

Ensure the lab user has write permission to C:\Lab. If access is denied, sign in to the administrator account, open File Explorer, right-click the Lab folder → Properties → Security → Edit, and grant the dedicated lab user Modify permission on this folder only. Do not change permissions on the C: drive or other system folders.

#### 2.13.2 Generate test events

Run these commands individually. They generate controlled activity to confirm Sysmon's visibility before the incident. Some commands return no visible output.

```powershell
cmd.exe /c echo EX10-Process-Test
```

```powershell
Set-Content -Value "Exercise 10 file creation validation" -Path C:\Lab\Validation\EX10-File-Test.txt
```

```powershell
New-Item -Path HKCU:\Software\NetworkSecurityLab\EX10-Registry-Test -Force
```

```powershell
New-ItemProperty -Path HKCU:\Software\NetworkSecurityLab\EX10-Registry-Test -Name Validation -Value "EX10-Registry-Value-Test" -PropertyType String -Force
```

```powershell
Test-NetConnection 172.16.77.10 -Port 80
```

```powershell
Resolve-DnsName ubuntu.lab.local -Server 172.16.77.1
```

**Command explanation:**

- `cmd.exe /c` — Runs a single harmless command and exits.
- `Set-Content` — Writes text to the specified file.
- `New-Item` — Creates the specified registry key.
- `New-ItemProperty` — Creates a test registry value. `HKCU` refers to the current user's registry hive.
- `Resolve-DnsName` — Performs a DNS lookup against the specified server.

#### 2.13.3 Verify generated events

Open a separate administrative PowerShell window. Set the log name and a recent time window:

```powershell
$log = 'Microsoft-Windows-Sysmon/Operational'
$since = (Get-Date).AddMinutes(-5)
```

Query recent process creation:

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=1;StartTime=$since} -MaxEvents 100 | Where-Object {$_.Message -match 'EX10-Process-Test'} | Select-Object -First 1 TimeCreated,Id,Message | Format-List
```

**Command explanation:**

- `-FilterHashtable` — Filters within the event log by log name, ID and time.
- `-MaxEvents` — Limits the number of matching records retrieved.
- `Where-Object` — Filters those records by a relevant text pattern.
- `Select-Object -First 1` — Selects the first matching record.
- `Format-List` — Displays the fields vertically so long messages are easier to read.

**Output interpretation:** Find `Image`, `CommandLine`, `ParentImage`, `ProcessId`, and `ProcessGuid`. The `cmd.exe` process should reference the harmless test command.

![Sysmon process creation test](../../images/10-incident-investigation/windows-sysmon-process-event-verification.png)

The reference screenshot uses the equivalent `cmd.exe /k echo EX10-Process-Test` validation; `/c` exits automatically after the echo.

For the remaining tests, run these commands separately:

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=11;StartTime=$since} -MaxEvents 100 | Where-Object {$_.Message -match 'EX10-File-Test\.txt'} | Select-Object -First 1 TimeCreated,Id,Message | Format-List
```

![Sysmon file creation test](../../images/10-incident-investigation/windows-sysmon-file-event-verification.png)

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=12,13;StartTime=$since} -MaxEvents 100 | Where-Object {$_.Message -match 'EX10-Registry-Test'} | Select-Object -First 3 TimeCreated,Id,Message | Format-List
```

![Sysmon registry key event test](../../images/10-incident-investigation/windows-sysmon-registry-key-event-verification.png)
![Sysmon registry value event test](../../images/10-incident-investigation/windows-sysmon-registry-value-event-verification.png)

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=3;StartTime=$since} -MaxEvents 100 | Where-Object {$_.Message -match '172\.16\.77\.10'} | Select-Object -First 1 TimeCreated,Id,Message | Format-List
```

![Sysmon network connection test](../../images/10-incident-investigation/windows-sysmon-network-event-verification.png)

The captured Event ID 3 example came from the earlier temporary NAT provisioning phase. It shows a public HTTPS destination; the isolated-lab test above uses Ubuntu instead. Do not re-enable internet access to reproduce the screenshot.

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=22;StartTime=$since} -MaxEvents 100 | Where-Object {$_.Message -match 'ubuntu\.lab\.local'} | Select-Object -First 1 TimeCreated,Id,Message | Format-List
```

![Sysmon DNS query test](../../images/10-incident-investigation/windows-sysmon-dns-event-verification.png)

The captured Event ID 22 example likewise shows a Microsoft DNS query from the earlier provisioning phase. The current validation uses the lab DNS server and an internal name.

| Event ID | Relevant output |
|---|---|
| 1 | Process image, parent image, command line |
| 11 | Image, target filename |
| 12 / 13 | Registry object or value, image, details |
| 3 | Image, source and destination IP and port |
| 22 | Image, query name, query status |

If a query does not find the event, confirm the Sysmon service and configuration, repeat only that harmless test, reset `$since` to a recent time, and check again immediately. A limited query may omit older records; increase `-MaxEvents` or widen the time window selectively. Avoid scanning the entire busy log.

![Correlation of earlier Sysmon validation events using a shared PowerShell ProcessGuid and UTC timestamps](../../images/10-incident-investigation/windows-sysmon-process-event-correlation.png)

The diagram summarizes the earlier provisioning-phase validation session. Correlate your current isolated-lab events by their actual identifiers and UTC timestamps rather than expecting the example values.

Remove the temporary test artifacts under the same user that created them:

```powershell
Remove-Item C:\Lab\Validation\EX10-File-Test.txt
Remove-Item C:\Lab\Validation
Remove-Item HKCU:\Software\NetworkSecurityLab\EX10-Registry-Test -Recurse
```

**Command explanation:**

- `Remove-Item` — Removes the specified test artifact.
- `-Recurse` — Includes child registry entries. Use only the exact exercise key.

Keep the historical Sysmon records.

Take a snapshot of the clean, monitored Windows endpoint before running the simulator. In VirtualBox Manager, select the VM's **Snapshots** view and select **Take**, naming it `EX10-Clean-Endpoint-Baseline`.

![Clean Windows endpoint baseline snapshot before incident simulator execution](../../images/10-incident-investigation/windows-clean-endpoint-baseline-snapshot.png)

## Task 3 — Incident Simulator Development

### 3.1 Understand the simulation

![Intended simulation behavior](../../images/10-incident-investigation/intended_simulation_behavior.png)

The application performs four sequential operations with short delays between them so they can be observed individually:

| Activity | Expected telemetry |
|---|---|
| Launch a harmless child process | Sysmon Event ID 1 |
| Write two fabricated training files | Sysmon Event ID 11 |
| Set non-executing current-user registry markers | Sysmon Event IDs 12 and 13 |
| Send a fixed HTTP GET request | Sysmon Event ID 3, firewall logs, Suricata alert, Kali access log |

The final HTTP request uses TCP port 8080 and a recognizable training URI. Port numbers alone are not a reliable indication of legitimacy: suspicious communication can also occur over common protocols such as HTTP and DNS. The simulator uses a direct IP address and does not require a DNS query for the HTTP request.

**Choose a path:**

- **Build from source:** Continue to Step 3.2. Review the C# application and build it using the .NET SDK.
- **Precompiled executable:** If you already downloaded the simulator ZIP, skip Steps 3.2–3.4 and go directly to [Step 3.5](#35-prepare-and-verify-the-executable). You must still complete Windows monitoring and the remaining network and investigation tasks.

### 3.2 Verify the .NET SDK and create the project

If developing from source, open PowerShell:

```powershell
dotnet --version
dotnet --list-sdks
dotnet --list-runtimes
```

**Command explanation:**

- `dotnet --version` — Displays the selected SDK version.
- `--list-sdks` — Lists installed SDKs.
- `--list-runtimes` — Lists installed runtimes.

Verify a supported .NET 10 SDK and .NET 10 runtime are available.

![.NET SDK verification](../../images/10-incident-investigation/windows-dotnet-sdk-verification.png)

Create the project directory:

```powershell
mkdir C:\Lab\Development\EX10-Incident-Simulator
cd C:\Lab\Development\EX10-Incident-Simulator
dotnet new console --no-restore
ls
```

**Command explanation:**

- `dotnet new console` — Creates a basic console application project.
- `--no-restore` — Skips dependency restoration while creating the project.

The generated `Program.cs` contains a Hello World example. The project file defines the build settings. To validate the SDK before adding the simulator, create a local `NuGet.Config` with the contents of [the provided configuration](simulation/source/NuGet.Config), then run:

```powershell
dotnet restore
dotnet build --no-restore
dotnet run --no-build
```

**Command explanation:**

- `dotnet restore` — Resolves the project's dependencies.
- `dotnet build --no-restore` — Compiles using the existing restore.
- `dotnet run --no-build` — Executes the compiled Hello World example without rebuilding.

Expect a successful build and the Hello World message. These template files will be replaced with the exercise-specific source.

### 3.3 Add the exercise source files

The three files are available in the [simulation/source](simulation/source/) directory. Transfer them into the Windows lab VM while it is clean and before simulation, or copy their contents into the corresponding files using Notepad.

Open each file individually:

```powershell
notepad Program.cs
```

Replace the entire existing content with the contents of [Program.cs](simulation/source/Program.cs). Save the file.

```powershell
notepad EX10-Incident-Simulator.csproj
```

Replace the project settings with [EX10-Incident-Simulator.csproj](simulation/source/EX10-Incident-Simulator.csproj). Save the file. This sets the target to `net10.0-windows`.

```powershell
notepad NuGet.Config
```

Create this file if prompted and paste the contents of [NuGet.Config](simulation/source/NuGet.Config). Save it with its exact name. This configuration clears package sources, because the project has no external NuGet dependencies and is built offline with the required SDK already installed.

```powershell
ls
```

Verify the three files exist in the project directory. If you transferred them using a host integration feature, disable the integration before running the simulator.

Review the supplied source: the process execution is a fixed echo command, the two files contain fabricated text, the registry values are markers only, and the HTTP response is not executed or used as instructions.

### 3.4 Restore and compile the project

![.NET application build process](../../images/10-incident-investigation/dotnet_application_build_process.png)

The SDK supplies the tooling needed to restore dependencies, compile the C# code, and prepare an application. The runtime is what executes the compiled program. In this exercise, the required runtime and SDK are already installed for the source-build option.

```powershell
dotnet restore
```

```powershell
dotnet build -c Release --no-restore
```

**Command explanation:**

- `dotnet restore` — Resolves the project's dependencies using the configured package sources and installed reference packs.
- `dotnet build` — Compiles the source.
- `-c Release` — Selects the Release build configuration.
- `--no-restore` — Reuses the completed restore.

A successful build returns zero errors. If restoration fails, verify the SDK and runtime were provisioned and that `NuGet.Config` and the project target are correct. Do not reconnect the operational lab to the internet.

For a local runtime-dependent executable, prepare the application files:

```powershell
dotnet publish -c Release --no-restore -o publish
```

```powershell
cd publish
ls
```

**Command explanation:**

- `dotnet publish` — Prepares the application's runnable output.
- `-o publish` — Places the output in the named directory.

Confirm `EX10-Incident-Simulator.exe` and its accompanying application files appear. Keep the entire local publish directory intact. This build uses the installed .NET runtime. Do not execute it yet.

### 3.5 Prepare and verify the executable

**If using the precompiled release:** Follow the [Simulator Documentation](simulation/README.md) to obtain the release, once available. Extract the ZIP into a dedicated folder within Windows, for example `C:\Lab\Simulation`. Keep any files included in the release together. Open a regular PowerShell and change to that directory.

```powershell
cd C:\Lab\Simulation
ls
```

**If building from source:** Use the `publish` directory created in Step 3.4.

In either case, compute the executable hash:

![SHA-256 comparison workflow for original and downloaded executable](../../images/10-incident-investigation/sha256_file_integrity_verification.png)

```powershell
Get-FileHash .\EX10-Incident-Simulator.exe -Algorithm SHA256
```

**Command explanation:**

- `Get-FileHash` — Calculates a cryptographic hash of the specified file.
- `-Algorithm SHA256` — Selects SHA-256.

For the precompiled release, compare the result with [SHA256SUMS.txt](simulation/SHA256SUMS.txt). Do not run the downloaded file if it differs. A locally compiled executable may legitimately have a different hash; record the hash of your own artifact for later investigation.

![SHA-256 hash calculated for the locally built incident simulator](../../images/10-incident-investigation/windows-simulator-sha256-verification.png)

The executable is retained for future training. Do not delete it during artifact eradication.

## Task 4 — Network Detection and Logging

![Incident detection and evidence collection architecture](../../images/10-incident-investigation/incident_detection_architecture.png)

### 4.1 Prepare Kali's harmless HTTP endpoint

Kali must be connected only to `Lab-External`. Open a terminal:

```bash
ip -br addr
ip route
ip route get 172.16.77.12
```

Confirm the return route to Windows uses `192.168.50.1` via the external interface.

Create a dedicated folder and response file:

```bash
mkdir -p ~/EX10/http
printf '%s\n' 'EX10 - Benign Training Response' > ~/EX10/http/EX10-training
cd ~/EX10/http
ls
```

**Command explanation:**

- `mkdir -p` — Creates the directory and any missing parent directories.
- `printf` — Prints the specified static text.
- `>` — Writes the text into the named file.

Start the listener in a terminal:

```bash
python3 -u -m http.server 8080 --bind 192.168.50.10 --directory ~/EX10/http 2>&1 | tee -a ~/EX10/http-server.log
```

**Command explanation:**

- `python3 -m http.server` — Starts Python's built-in HTTP server.
- `-u` — Disables output buffering.
- `8080` — Listening TCP port.
- `--bind` — Restricts the listener to Kali's lab IP.
- `--directory` — Serves only the dedicated training directory.
- `2>&1` — Combines error and standard output.
- `tee -a` — Displays output and appends it to the access log.

Keep this terminal open. The listener is a simple file server, not a remote command server.

In a second Kali terminal:

```bash
ss -lntp | grep ':8080'
curl --max-time 5 http://192.168.50.10:8080/EX10-training
```

**Command explanation:**

- `curl` — Requests the static HTTP resource.
- `--max-time 5` — Limits the request to five seconds.

Expect port 8080 to be listening and the static training response. The local request verifies the listener but does not traverse OPNsense.

![Kali HTTP listener](../../images/10-incident-investigation/kali-http-listener-verification.png)

If Kali is restarted, start the same listener command again before continuing. Keep the append flag so previous evidence remains available.

### 4.2 Configure a dedicated logged firewall rule

![Outbound Windows to Kali traffic traverses the OPNsense LAN and WAN interfaces](../../images/10-incident-investigation/outbound_firewall_traffic_inspection.png)

From the Windows VM browser, open OPNsense at `https://172.16.77.1`. Navigate to **Firewall → Rules → LAN** and select **+ Add**.

| Field | Value |
|---|---|
| Action | Pass |
| Enabled / Quick | Checked |
| Interface | LAN |
| Direction | In |
| TCP/IP version | IPv4 |
| Protocol | TCP |
| Source | Single host `172.16.77.12/32` |
| Source port | Any |
| Destination | Single host `192.168.50.10/32` |
| Destination port range | Other: `8080` (both ends if shown) |
| Log | Checked |
| State type | Keep state |
| Gateway | Default |
| Description | `EX10 - Windows Outbound HTTP Monitoring` |

Leave inversion unchecked and unrelated fields at their defaults. Save.

![OPNsense training pass rule — part 1](<../../images/10-incident-investigation/opnsense-incident-outbound-firewall-rule(1).png>)
![OPNsense training pass rule — part 2](<../../images/10-incident-investigation/opnsense-incident-outbound-firewall-rule(2).png>)

The default LAN allow rule may also match this connection. Place the dedicated logged rule **above** the broad LAN allow rule so that the exercise traffic is attributed to the intended rule.

To move the rule in the GUI:

1. On **Firewall → Rules → LAN**, check the selection box beside the EX10 rule.
2. Find the broad LAN allow rule. Use the move-arrow control on that row to move the selected rule above it (hover over the icon to confirm its function).
3. Verify the order visually.
4. Click **Apply changes** and refresh the page.

![OPNsense LAN rule order](../../images/10-incident-investigation/opnsense-incident-firewall-rule-order.png)

On the OPNsense console:

```sh
pfctl -sr | grep -E '172\.16\.77\.12|8080|allow LAN'
```

**Command explanation:**

- `pfctl -sr` — Displays the active packet-filter rules.
- `grep -E` — Filters using an extended regular expression.

Confirm the narrow Windows-to-Kali pass rule is active and evaluated before the general LAN pass. The automatically generated rule labels and IDs will differ between installations. If the output does not reflect the GUI, check for unapplied changes first.

### 4.3 Check outbound NAT

Navigate to **Firewall → NAT → Outbound**. Retain the existing mode and rules. The documented lab used automatic outbound NAT; no source-address translation was observed for this connection.

On OPNsense:

```sh
pfctl -sn
```

**Command explanation:**

- `pfctl -sn` — Displays active NAT rules.

Do not create port forwarding or enable internet access. The two lab subnets are already routed by OPNsense and Kali has the required return route.

### 4.4 Validate the HTTP connection and firewall logging

From Windows PowerShell:

```powershell
curl.exe --max-time 5 http://192.168.50.10:8080/EX10-training
```

**Command explanation:**

- `curl.exe` — Explicitly invokes the native curl executable in Windows.
- `--max-time 5` — Limits the request duration.

The response should contain the benign training text. On Kali, confirm a new request with status code `200` and the Windows source address.

![Initial Windows cross-network HTTP validation with status 200](../../images/10-incident-investigation/windows-external-http-connectivity-verification.png)

If OPNsense or the listener was restarted, repeat the validation to confirm the connection still succeeds. The reference run used the query strings `?phase=validation` and `?phase=post-restart-validation` to distinguish those checks.

![Windows post-restart HTTP validation with status 200](../../images/10-incident-investigation/windows-firewall-rule-validation.png)
![Kali HTTP access log](../../images/10-incident-investigation/kali-cross-network-http-request-verification.png)

In OPNsense, open **Firewall → Log Files → Live View**. Filter for the Windows source IP, Kali destination IP, and port 8080. Locate the inbound LAN pass entry for the dedicated rule.

On Debian:

```bash
sudo grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '172.16.77.12,192.168.50.10' | tail -n 5
```

**Output interpretation:** Look for the LAN interface `em1`, action `pass`, direction `in`, protocol TCP and destination port 8080. A corresponding WAN outbound pass may also appear. These are observations of one traversing connection, not separate incidents.

![Debian forwarded firewall log](../../images/10-incident-investigation/debian-incident-firewall-log-verification.png)

On OPNsense, inspect the active rule counters with `pfctl -vvsr`. Find the dedicated logged pass rule by its source, destination and port, or use its actual rule label to filter the output. Confirm that traffic increased its packet and state-creation counters.

![Packet-filter pass rule statistics and state-creation counters](../../images/10-incident-investigation/opnsense-incident-firewall-rule-statistics.png)

If Windows cannot reach Kali, verify the listener is still running, the Windows IP and route are correct, Kali's return route is present, and the narrow pass rule has actually been applied. Do not add an unrestricted WAN exception.

### 4.5 Enable Suricata

![Firewall policy evaluation compared with IDS signature detection](../../images/10-incident-investigation/firewall_vs_ids_detection.png)

Open **Services → Intrusion Detection → Administration → Settings** in OPNsense. If the IDS rulesets from Exercise 7 have not been downloaded, follow the controlled provisioning instructions in that exercise before continuing. Restore network isolation afterward.

Record the original settings so they can be restored after this exercise. Enable Advanced mode if necessary.

| Field | Value |
|---|---|
| Enabled | Checked |
| Capture mode | PCAP live mode (IDS) |
| IPS / blocking mode | Disabled |
| Interfaces | WAN |
| Promiscuous mode | Leave at baseline |
| Home networks | `172.16.77.0/24` |
| Enable syslog alerts | Checked |
| Enable EVE syslog output | Unchecked |

Retain the existing pattern matcher, log rotation, and previously downloaded rule files. Click **Save**, then **Apply**.

The HOME_NET value identifies the protected LAN, so the Kali external network is treated as external despite using a private IP range.

![Suricata IDS settings](../../images/10-incident-investigation/opnsense-incident-suricata-configuration.png)

On the OPNsense console:

```sh
service suricata status
pgrep -lf suricata
grep -E 'HOME_NET:|EXTERNAL_NET:' /usr/local/etc/suricata/suricata.yaml
```

**Command explanation:**

- `service suricata status` — Displays whether Suricata is running.
- `pgrep -lf` — Lists matching processes and their command lines.
- `grep -E` — Displays the two network variable definitions.

Verify Suricata reports a running process with a PID, HOME_NET includes `172.16.77.0/24`, and EXTERNAL_NET is the inverse of HOME_NET. If the service is stopped and `pgrep` returns nothing, confirm that **Enabled** was checked and the GUI changes were applied. Check this before modifying any configuration files.

### 4.6 Create the custom HTTP signature

The custom signature will identify the training HTTP request by its URI. This is a controlled detection rule; it is not intended to identify every form of malicious HTTP traffic.

On the OPNsense console, check for a conflicting SID:

```sh
grep -R 'sid:10000010;' /usr/local/etc/suricata/
```

**Command explanation:**

- `grep -R` — Searches files recursively.
- SID `10000010` — The local signature identifier observed in the completed exercise.

No matching output is expected on a clean lab. If the identical EX10 rule already exists, inspect it rather than creating a duplicate. If the SID belongs to another rule, select an unused local SID and use it consistently throughout the walkthrough.

Create the local rule file with the FreeBSD easy editor:

```sh
ee /usr/local/etc/suricata/local-ex10.rules
```

Type the following as **one line**. If the terminal wraps the display, do not insert a second line.

```text
alert http $HOME_NET any -> $EXTERNAL_NET 8080 (msg:"LOCAL EX10 Simulated HTTP Communication"; flow:established,to_server; http.uri; content:"/EX10-training"; sid:10000010; rev:1;)
```

Press **Esc**, select **leave editor**, and select **save changes** when prompted.

**Rule explanation:**

| Component | Meaning |
|---|---|
| `alert http` | Generates an alert when the HTTP rule matches |
| `$HOME_NET any -> $EXTERNAL_NET 8080` | Internal source, any source port, to external TCP port 8080 |
| `flow:established,to_server` | Matches established client-to-server traffic |
| `http.uri` | Inspects the HTTP request URI |
| `content:"/EX10-training"` | Matches the training URI text |
| `sid:10000010` | Local rule identifier |
| `rev:1` | Rule revision |

Use the exact capitalization and punctuation.

![Suricata signature header, rule options and matching alert](../../images/10-incident-investigation/suricata_signature_structure.png)

```sh
cat /usr/local/etc/suricata/local-ex10.rules
suricata -T -c /usr/local/etc/suricata/suricata.yaml -S /usr/local/etc/suricata/local-ex10.rules
```

Immediately check the exit status. In the default OPNsense shell documented during the exercise:

```sh
echo $?
```

If using a C-style shell that does not support `$?`, use `echo $status` instead.

**Command explanation:**

- `cat` — Displays the saved rule.
- `suricata -T` — Validates the configuration without starting capture.
- `-c` — Selects the configuration file.
- `-S` — Tests the specified signature file exclusively.
- `echo $?` — Displays the previous command's exit code in a POSIX-style shell.

Expect successful validation and exit status 0. Resolve syntax errors before proceeding.

![Custom HTTP signature](../../images/10-incident-investigation/opnsense-custom-http-detection-signature.png)

### 4.7 Integrate the local ruleset

Inspect the generated rule list and the OPNsense custom-configuration instructions:

```sh
cat /usr/local/etc/suricata/installed_rules.yaml
cat /usr/local/etc/suricata/conf.d/README
```

Do not edit `suricata.yaml` directly; it is generated by OPNsense. Do not overwrite the existing installed rules or third-party rule files.

Create a YAML file in the custom-configuration directory:

```sh
ee /usr/local/etc/suricata/conf.d/local-ex10.yaml
```

Enter the following configuration, using **two spaces** before each hyphen. Do not use the Tab key.

```yaml
%YAML 1.1
---
rule-files:
  - OPNsense.rules
  - emerging-attack_response.rules
  - emerging-policy.rules
  - emerging-scan.rules
  - emerging-web_server.rules
  - /usr/local/etc/suricata/local-ex10.rules
```

The first five entries represent the existing generated rulesets in the documented lab. Copy the precise filenames, including capitalization, from your own `installed_rules.yaml` if they differ. Retain every existing active rule file, because the override replaces the rule-file list.

Save using **Esc → leave editor → save changes**.

![Suricata local YAML configuration](../../images/10-incident-investigation/opnsense-custom-suricata-yaml-configuration.png)

Validate the combined configuration:

```sh
suricata -T -v -c /usr/local/etc/suricata/suricata.yaml --include /usr/local/etc/suricata/conf.d/local-ex10.yaml
```

**Command explanation:**

- `-v` — Increases verbosity.
- `--include` — Explicitly includes the new YAML file for this validation.

Continue only if configuration validation succeeds. An informational message about redefining `rule-files` is expected.

Regenerate OPNsense's managed configuration:

```sh
configctl template reload OPNsense/IDS
grep -A 10 '^include:' /usr/local/etc/suricata/suricata.yaml
```

**Command explanation:**

- `configctl template reload OPNsense/IDS` — Regenerates the IDS configuration using OPNsense's template.
- `grep -A 10` — Displays the matching line and ten following lines.

Check that the generated configuration includes both `installed_rules.yaml` and `conf.d/local-ex10.yaml`. If it does not, verify the file location and extension and inspect the custom-configuration README.

Run a final validation **without** explicitly including the override:

```sh
suricata -T -v -c /usr/local/etc/suricata/suricata.yaml
```

Confirm there are no configuration errors.

![Suricata configuration validation](../../images/10-incident-investigation/opnsense-suricata-configuration-validation.png)

Restart Suricata and confirm it is running:

```sh
configctl ids restart
service suricata status
pgrep -lf suricata
```

![Custom ruleset activation](../../images/10-incident-investigation/opnsense-suricata-custom-ruleset-activation.png)

The GUI may display a manual-configuration-override warning while the custom YAML file exists. This is expected. A running service and successful validation establish configuration readiness, not detection effectiveness.

### 4.8 Validate the custom signature

Confirm Kali's listener is still running, Windows is on the internal network, and Kali's temporary LAN adapter is disabled.

Run on Windows:

```powershell
curl.exe --max-time 5 http://192.168.50.10:8080/EX10-training
```

Confirm the benign training response.

In OPNsense, open **Services → Intrusion Detection → Administration → Alerts**. Refresh the page and filter for the time of the request or SID `10000010`.

![Custom HTTP detection alert](../../images/10-incident-investigation/opnsense-suricata-custom-http-alert.png)

| Alert field | Expected value |
|---|---|
| SID | 10000010 |
| Alert Info | LOCAL EX10 Simulated HTTP Communication |
| Interface | WAN |
| Source | 172.16.77.12 |
| Destination | 192.168.50.10 |
| Destination port | 8080 |
| Action | allowed (IDS alert only) |

The alert confirms that the intended traffic matched the signature. The IDS action does not establish whether the firewall passed the traffic; the firewall logs and HTTP response establish those observations separately.

On Debian, check that Suricata's traditional syslog alert was forwarded:

```bash
sudo grep -F 'LOCAL EX10 Simulated HTTP Communication' /var/log/remote/172.16.77.1/syslog.log | tail -n 5
```

The alert should contain the signature identifier and the source and destination addresses and ports.

![Debian forwarded Suricata alert](../../images/10-incident-investigation/debian-centralized-suricata-alert.png)

If nothing appears, first verify OPNsense Settings was saved and applied, syslog alerts are enabled, Suricata is running, and the remote target at **System → Settings → Logging → Remote** includes Suricata messages. Verify the Debian listener and firewall log receipt again before changing detection logic.

The curl test is a **preparation** event. Record its timestamp and distinguish it from later execution of the simulator.

## Task 5 — Incident Simulation

### 5.1 Confirm readiness

![Benign simulator HTTP request, OPNsense inspection and Kali response](../../images/10-incident-investigation/simulated_http_communication.png)

- Windows has the correct LAN IP, Sysmon is running, and the event log has sufficient retention.
- OPNsense has the dedicated logged pass rule and active custom Suricata signature.
- Debian is receiving firewall and IDS events.
- Kali is listening on TCP 8080 and uses only its external network adapter.
- The application and hash have been verified; shared clipboard, drag and drop and shared folders are disabled.
- All five VMs have reasonably aligned clocks, and no VM is connected to the internet.

Keep the listener running on Kali. On Windows, use the regular lab account (do not run the simulator as administrator). If needed, use a separate administrator PowerShell window solely for event-log investigation.

### 5.2 Execute the simulator

Change to the directory containing your simulator. For the documented source project:

```powershell
cd C:\Lab\Development\EX10-Incident-Simulator\publish
ls
```

If using the precompiled release, change to your extraction directory instead.

Record the UTC time and execute the simulator:

```powershell
(Get-Date).ToUniversalTime()
```

```powershell
.\EX10-Incident-Simulator.exe
```

**Command explanation:**

- `.\` — Executes the file from the current directory rather than searching the system PATH.
- `(Get-Date).ToUniversalTime()` — Returns the current time in UTC.

**Expected output:**

- A start timestamp and the training simulation label.
- A harmless child process message.
- File and registry activity stages.
- HTTP status `200`.
- A completion timestamp.

![Simulator execution during the second run](../../images/10-incident-investigation/windows-incident-simulator-execution.png)

Record the actual start and completion timestamps. Confirm Kali shows a corresponding `GET /EX10-training` with HTTP 200, and the IDS has a new alert within the execution window.

The simulator console screenshot above is from the second execution. The following screenshots record network evidence from the **first** execution, before the repeat used for the full endpoint investigation in Task 6. Keep the time and source port of each execution separate.

![Kali HTTP request logged during the first simulator execution](../../images/10-incident-investigation/kali-incident-http-request.png)

![First-run firewall and Suricata evidence forwarded to Debian](../../images/10-incident-investigation/debian-incident-centralized-network-logs.png)

If the connection fails, verify the listener, route, and applied firewall rule. Do not disable Windows security protections. If endpoint events have already aged out, retain what evidence remains and repeat the simulation once after increasing log retention. Document the subsequent execution as a separate run.

## Task 6 — Incident Investigation

### 6.1 Establish the scope and preserve the execution window

The initial question is whether the suspicious activity visible on the network can be tied to a particular endpoint and process.

On the Windows VM, record the UTC start and completion time printed by the application. The original execution generated valid network evidence, but the older Sysmon events were not all available later. The documented investigation therefore uses a **second execution** for endpoint and network correlation. Do not combine the two runs into one timeline.

For the following commands open PowerShell **as administrator**. Define a bounded event window. The example below represents the verified second run; **replace these timestamps with your own recorded execution window**.

```powershell
$log = 'Microsoft-Windows-Sysmon/Operational'
$start = ([datetimeoffset]'2026-12-21T01:16:50Z').LocalDateTime
$end = ([datetimeoffset]'2026-12-21T01:17:20Z').LocalDateTime
$sim = 'EX10-Incident-Simulator.exe'
```

**Command explanation:**

- `$log`, `$start`, `$end`, and `$sim` — Variables reused in subsequent commands.
- `[datetimeoffset]` — Interprets the supplied timestamp including its UTC offset.
- `.LocalDateTime` — Converts the timestamp to the local representation for event filtering.

Use a small margin before and after your actual execution. On systems configured to UTC, the local display and UTC values agree. If a query finds no matching events, confirm the time window covers the run and that Sysmon remains active.

### 6.2 Identify the initial executable and child process

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=1;StartTime=$start;EndTime=$end} | Where-Object {$_.Message -match [regex]::Escape($sim)} | Sort-Object TimeCreated | Select-Object TimeCreated,Id,Message | Format-List
```

**Command explanation:**

- `Id=1` — Restricts results to process creation.
- `StartTime` / `EndTime` — Restrict the query to the recorded execution window.
- `[regex]::Escape($sim)` — Treats the executable name as literal text.
- `Sort-Object TimeCreated` — Orders results chronologically.

Identify the simulator process and its child `cmd.exe`. Inspect the following fields:

| Field | Interpretation |
|---|---|
| Image | Path to the executable |
| CommandLine | Command and arguments associated with execution |
| User | Account under which the process ran |
| ParentImage | Executable that launched the process |
| ProcessId | Numeric process ID (PID) |
| ParentProcessId | Numeric PID of the parent |
| ProcessGuid | Correlation identifier for this process instance |
| Hashes | Executable hash recorded by Sysmon |

![Simulator process creation — part 1](../../images/10-incident-investigation/windows-sysmon-simulator-process-creation.png)
![Simulator process creation — part 2](../../images/10-incident-investigation/windows-sysmon-child-process-creation.png)

The second documented execution showed the following relationship:

```text
powershell.exe (PID 7384)
    |
    +-- EX10-Incident-Simulator.exe (PID 10080)
            |
            +-- cmd.exe (PID 10148)
```

The simulator's `ProcessGuid` was `{b0f3c401-7e0c-6b28-1102-000000000c00}`. Your process IDs and GUID will differ. Copy the simulator's actual GUID exactly, including the braces, into a variable for subsequent queries:

```powershell
$guid = '{b0f3c401-7e0c-6b28-1102-000000000c00}'
```

Replace this example with your value. A PID can be reused, so use the GUID where available to associate activity with the correct instance.

### 6.3 Investigate file activity

On Windows:

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=11;StartTime=$start;EndTime=$end} | Where-Object {$_.Message -match [regex]::Escape($guid)} | Sort-Object TimeCreated | Select-Object TimeCreated,Id,Message | Format-List
```

**Output interpretation:** Identify `UtcTime`, `ProcessGuid`, `Image`, `TargetFilename` and `CreationUtcTime`.

![Simulator file creation events](../../images/10-incident-investigation/windows-sysmon-file-creation-events.png)

The relevant files are:

- `C:\Lab\IncidentArtifacts\simulation.txt`
- `C:\Lab\IncidentArtifacts\training-record.txt`

Inspect them without modifying them:

```powershell
cd C:\Lab\IncidentArtifacts
ls
Get-Content .\simulation.txt
Get-Content .\training-record.txt
```

**Command explanation:**

- `Get-Content` — Displays a text file's contents.

The files contain fabricated training data. They were created during the first run and overwritten during the second run. The original creation time can differ from the second event's UTC timestamp. This is consistent with Event ID 11 recording both file creation and overwrite activity.

### 6.4 Investigate registry changes

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=12,13;StartTime=$start;EndTime=$end} | Where-Object {$_.Message -match [regex]::Escape($guid) -and $_.Message -match 'NetworkSecurityLab'} | Sort-Object TimeCreated | Select-Object TimeCreated,Id,Message | Format-List
```

**Command explanation:**

- `Id=12,13` — Retrieves registry object creation/deletion and value-set events.
- `-and` — Requires both conditions to match.

![Simulator registry events — part 1](../../images/10-incident-investigation/windows-sysmon-registry-persistence-marker.png)
![Simulator registry events — part 2](../../images/10-incident-investigation/windows-sysmon-registry-simulation-status.png)

From a PowerShell window running as the **same lab user** that executed the simulator:

```powershell
Get-ItemProperty HKCU:\Software\NetworkSecurityLab\EX10
```

**Command explanation:**

- `Get-ItemProperty` — Displays the values under the specified registry key.

Expected values:

| Value name | Data |
|---|---|
| SimulationStatus | EX10-Training |
| PersistenceSimulation | Non-Executing Marker |

These markers do not establish persistence; no autostart mechanism was configured. In the second run, the key already existed, so the relevant events were value-set events rather than new-key creation. Windows may represent the user hive in Sysmon as `HKU\<user SID>\...`. Incidental operating-system registry activity is not automatically attributable to the training marker.

### 6.5 Investigate the network connection

On Windows:

```powershell
Get-WinEvent -FilterHashtable @{LogName=$log;Id=3;StartTime=$start;EndTime=$end} | Where-Object {$_.Message -match [regex]::Escape($guid)} | Sort-Object TimeCreated | Select-Object TimeCreated,Id,Message | Format-List
```

**Output interpretation:**

- `Image` — Executable associated with the connection.
- `Initiated: true` — The process initiated the connection.
- `Protocol` — TCP.
- `SourceIp` / `SourcePort` — Client address and temporary source port.
- `DestinationIp` / `DestinationPort` — Target address and service port.
- `ProcessGuid` — Matches the simulator instance from Step 6.2.

![Sysmon incident network connection](../../images/10-incident-investigation/windows-sysmon-network-connection-event.png)

The documented second run recorded:

| Field | Observed value |
|---|---|
| UTC time | 2026-12-21 01:17:07.580 |
| Source | 172.16.77.12:63472 |
| Destination | 192.168.50.10:8080 |
| Transport | TCP |
| PID | 10080 |
| Initiated | true |

The combination of the two addresses, two ports and transport protocol is the network five-tuple. Record your actual source port for the next step.

### 6.6 Correlate the firewall and IDS evidence on Debian

On Debian, search the centralized firewall log for the observed Windows source port. Substitute your own port for `63472`.

```bash
sudo grep -F '63472' /var/log/remote/172.16.77.1/syslog.log | tail -n 10
```

![Centralized firewall and IDS event correlation](../../images/10-incident-investigation/debian-centralized-incident-correlation.png)

Identify:

| Source | Relevant fields in the documented run |
|---|---|
| filterlog (LAN) | `em1`, pass, in, TCP, 172.16.77.12:63472 → 192.168.50.10:8080 |
| filterlog (WAN) | `em0`, pass, out, matching TCP tuple |
| Suricata | `[1:10000010:1]`, LOCAL EX10 Simulated HTTP Communication, matching TCP tuple |

The entries show the same connection crossing the firewall and matching the IDS signature. The source address and port were unchanged between the LAN and WAN observations, consistent with no NAT translation on this path.

The captured firewall and IDS records were timestamped approximately 01:17:01 UTC, while Sysmon recorded the network event at 01:17:07.580 UTC. Do not artificially adjust one source's timestamp to force an exact match. The difference may reflect clock offset or event-recording behavior. Matching the full tuple and the execution window strengthens the correlation.

### 6.7 Confirm the application-layer result on Kali

On Kali, use a separate terminal while the listener remains running:

```bash
grep -F 'GET /EX10-training' ~/EX10/http-server.log | tail -n 10
```

Find the entry associated with the same execution window and Windows source address. It should show HTTP status `200`.

![Kali HTTP incident correlation](../../images/10-incident-investigation/kali-http-incident-correlation.png)

The application log confirms the targeted HTTP path was requested and served successfully. Python's basic HTTP access log does not necessarily display the client's source port, so associate it using source IP, URI and the nearby timestamp. The earlier curl validation is a separate request.

### 6.8 Reconstruct the incident timeline

The documented investigation used the following second-run observations. Times are UTC on December 21, 2026. Values from your lab will differ.

| UTC time | Evidence source | Observation |
|---|---|---|
| 01:17:00.425 | Sysmon ID 1 | PowerShell launched the simulator, PID 10080 |
| 01:17:00.586 | Sysmon ID 1 | Simulator launched cmd.exe, PID 10148 |
| ~01:17:01 | OPNsense filterlog / Suricata (forwarded to Debian) | Matching outbound connection permitted and HTTP signature matched |
| 01:17:02.726–02.728 | Sysmon ID 11 | Two training files written |
| 01:17:04.756 | Sysmon ID 13 | Non-executing registry values set |
| ~01:17:07 | Kali HTTP access log | Training URI requested and HTTP 200 returned |
| 01:17:07.580 | Sysmon ID 3 | Simulator's matching TCP connection recorded |

The infrastructure's recorded timestamp precedes the corresponding endpoint network event by several seconds. Preserve the original observations, state the discrepancy, and use the process GUID and network tuple to correlate activity. Do not infer a precise causal order from unsynchronized event timestamps alone.

```text
Windows endpoint               OPNsense WAN/LAN              Kali
----------------               ----------------              ----
Sysmon: process
Sysmon: files/registry
Sysmon: TCP connection  ---->  Firewall pass + IDS  ---->     HTTP GET /EX10-training
         |                            |                       HTTP 200
         |                            v
         |                     Debian syslog
         |                     (firewall + IDS)
         |
         +---- ProcessGuid associates endpoint events
```

Each source adds information unavailable from the others. Sysmon identifies the originating process; OPNsense shows the firewall decision and signature match; Kali shows the received application request. Together they support the conclusion that the benign simulation generated the intended activity.

### 6.9 Identify and document simulated indicators

Record the following indicators using your own investigative results:

| Indicator | Observed lab value |
|---|---|
| Endpoint | WIN11-LAB / 172.16.77.12 |
| Account | WIN11-LAB\labuser |
| Executable | EX10-Incident-Simulator.exe |
| Executable SHA-256 | Hash obtained from the executable or Sysmon Event ID 1 |
| Child process | cmd.exe (harmless training echo) |
| Files | simulation.txt and training-record.txt in C:\Lab\IncidentArtifacts |
| Registry key | HKCU\Software\NetworkSecurityLab\EX10 |
| External endpoint | 192.168.50.10:8080 (TCP) |
| HTTP URI | /EX10-training |
| IDS signature | 10000010 — LOCAL EX10 Simulated HTTP Communication |

The supplied precompiled release's checksum is in [SHA256SUMS.txt](simulation/SHA256SUMS.txt). Use your own locally calculated hash for a rebuilt executable. Do not treat a match on `cmd.exe`, a port, or an IP address by itself as proof of compromise.

Document the scope and limitations. In this scenario, the observed activity is associated with an authorized simulation on one Windows VM; the available evidence does not establish a real compromise, exfiltration, remote instruction execution, or actual persistence. Investigation of a real incident would require determining whether other hosts, identities or data were affected.

## Task 7 — Incident Response and Recovery

### 7.1 Preserve evidence

Before removing artifacts, retain the event details, screenshots, UTC timeline, indicator list, observed hashes and relevant log records.

Optionally export the Sysmon log from an elevated PowerShell:

```powershell
mkdir C:\Lab\Evidence
wevtutil epl Microsoft-Windows-Sysmon/Operational C:\Lab\Evidence\EX10-Sysmon.evtx
Get-FileHash C:\Lab\Evidence\EX10-Sysmon.evtx -Algorithm SHA256
```

**Command explanation:**

- `wevtutil epl` — Exports the named event log to an EVTX file.
- `Get-FileHash` — Calculates the exported file's SHA-256 hash for integrity comparison.

Do not overwrite an existing evidence export. If the file already exists, choose another filename. Retain the original logs and record when and how evidence was collected. A hash of an export confirms its integrity after collection, not the truth of every original event.

On Debian and Kali, retain the centralized and HTTP access logs. Do not truncate or delete them.

### 7.2 Determine the appropriate response

In a real incident, containment begins with understanding the scope and limiting immediate harm. Depending on the evidence, this may include quarantining an endpoint, disabling compromised accounts, restricting access to affected resources, and preserving volatile evidence.

This lab does not contain a genuinely compromised endpoint. The next step creates a **targeted network restriction to prevent subsequent communication with the same destination IP and service**. It is not comprehensive containment of a compromised endpoint, and does not by itself prevent lateral movement or other communications.

### 7.3 Implement the targeted firewall block

While the Kali HTTP server remains running, use OPNsense management access and navigate to **Firewall → Rules → LAN → + Add**.

| Field | Value |
|---|---|
| Action | Block |
| Enabled / Quick | Checked |
| Interface | LAN |
| Direction | In |
| TCP/IP version | IPv4 |
| Protocol | TCP |
| Source | Single host `172.16.77.12/32` |
| Source port | Any |
| Destination | Single host `192.168.50.10/32` |
| Destination port | Other: `8080` |
| Log | Checked |
| Description | `EX10 - Block Simulated Incident Communication` |

The destination is Kali at `192.168.50.10`, **not** OPNsense WAN at `192.168.50.1`.

Save. Select the block rule's checkbox and use the move-arrow control on the EX10 pass rule to place the block **above** it, as described in Step 4.2. The effective order must be:

```text
EX10 - Block Simulated Incident Communication
EX10 - Windows Outbound HTTP Monitoring
Default LAN allow rule
```

Click **Apply changes**. Verify the order and enabled status.

Navigate to **Firewall → Diagnostics → States** and filter for the Windows/Kali connection. If an existing matching TCP 8080 state remains, remove only that individual state using its delete control. An existing state can continue permitting a connection even after a rule change. Do not reset the entire state table.

### 7.4 Verify enforcement

From Windows, make a fresh request without rerunning the simulator:

```powershell
curl.exe --max-time 5 http://192.168.50.10:8080/EX10-training
```

The connection should time out. Kali's listener should still be operational and no new successful Windows request should appear.

If the benign response still appears, check the destination address, rule hierarchy, **Apply changes**, and existing connection state. The original block test initially used the firewall's WAN IP instead of Kali's IP; correcting the destination to `192.168.50.10` produced the expected timeout.

![Initial incorrect block rule targeting the OPNsense WAN address instead of Kali](../../images/10-incident-investigation/opnsense-incident-network-block-rule.png)

**Troubleshooting example:** The highlighted rule above contains the original incorrect destination, `192.168.50.1/32`. Do not copy that address; use `192.168.50.10/32` as specified in Step 7.3.

In OPNsense, open **Firewall → Log Files → Live View** and filter on the connection. Look for LAN inbound block, Windows source, Kali destination and port 8080.

On Debian:

```bash
sudo grep 'filterlog' /var/log/remote/172.16.77.1/syslog.log | grep -F '172.16.77.12,192.168.50.10' | grep -F ',8080,' | tail -n 10
```

Check for the new `block,in` event in the selected time window. The documented run confirmed the timeout after correcting the destination; a separate centralized block-log screenshot was not retained. Validate the block log in your own run to confirm enforcement, rather than relying solely on a timeout.

Confirm unrelated baseline connectivity remains available:

```powershell
Test-NetConnection 172.16.77.10 -Port 80
```

### 7.5 Eradicate the simulated artifacts

Do not delete the simulator executable, its source, or historical evidence. The goal is to remove the artifacts generated during execution.

Sign in to the same Windows lab account that ran the simulation. In PowerShell, inspect the paths:

```powershell
ls C:\Lab\IncidentArtifacts
Get-ItemProperty HKCU:\Software\NetworkSecurityLab\EX10
```

After preserving the evidence, remove only the exercise-specific files and registry key:

```powershell
Remove-Item C:\Lab\IncidentArtifacts\simulation.txt
```

```powershell
Remove-Item C:\Lab\IncidentArtifacts\training-record.txt
```

```powershell
Remove-Item HKCU:\Software\NetworkSecurityLab\EX10 -Recurse
```

If the artifact directory is now empty:

```powershell
Remove-Item C:\Lab\IncidentArtifacts
```

Do not recursively delete the entire `C:\Lab` folder or the parent registry key. If the directory contains other files, leave it intact.

Verify removal:

```powershell
Test-Path C:\Lab\IncidentArtifacts\simulation.txt
Test-Path C:\Lab\IncidentArtifacts\training-record.txt
Test-Path HKCU:\Software\NetworkSecurityLab\EX10
```

**Command explanation:**

- `Test-Path` — Returns `True` if the specified path exists, otherwise `False`.

All three should return `False`. HKCU checks must run under the same user that created the registry markers.

If you removed the empty artifact directory, `Test-Path C:\Lab\IncidentArtifacts` should also return `False`, as shown in the reference screenshot.

![Artifact removal verification](../../images/10-incident-investigation/windows-incident-artifact-removal-verification.png)

### 7.6 Restore the network baseline

On Kali, return to the listener terminal and press **Ctrl+C**.

```bash
ss -lntp | grep ':8080'
```

No matching listening socket should remain. Retain the HTTP log and training response file.

In OPNsense:

1. Open **Firewall → Rules → LAN**.
2. Delete only the EX10 block and pass rules using their trash controls.
3. Click **Apply changes** and refresh the rule list.
4. Leave the original LAN allow rule, original WAN ICMP exception, NTP rules and any persistent lab infrastructure unchanged.
5. Verify **Firewall → NAT → Outbound** remains in the original mode. No NAT change was required in this exercise.

### 7.7 Remove the local IDS configuration and restore its settings

Record any remaining alert evidence before changing the IDS configuration. On the OPNsense console:

```sh
ls -l /usr/local/etc/suricata/conf.d/
ls -l /usr/local/etc/suricata/local-ex10.rules
```

Confirm the files are the two created in this exercise. Remove only those files:

```sh
rm /usr/local/etc/suricata/conf.d/local-ex10.yaml
rm /usr/local/etc/suricata/local-ex10.rules
configctl template reload OPNsense/IDS
grep -A 10 '^include:' /usr/local/etc/suricata/suricata.yaml
```

**Command explanation:**

- `rm` — Removes the specified file.
- `configctl template reload` — Regenerates the managed configuration without the EX10 override.

Verify the EX10 YAML is no longer included. Validate the restored configuration:

```sh
suricata -T -c /usr/local/etc/suricata/suricata.yaml
```

Return to **Services → Intrusion Detection → Administration → Settings**. Restore the original Home networks and syslog alert settings recorded in Step 4.5. If the baseline IDS service was disabled, uncheck **Enabled**. Click **Save → Apply**.

On the console:

```sh
service suricata status
pgrep -lf suricata
```

The documented baseline had Suricata disabled. Verify it is stopped if that was your baseline. Retain previously installed third-party rulesets and historical logs.

### 7.8 Verify recovery and the final lab state

On Windows:

```powershell
Get-Service Sysmon64
Get-MpComputerStatus | Select-Object AntivirusEnabled,RealTimeProtectionEnabled,BehaviorMonitorEnabled
Get-NetFirewallProfile | Select-Object Name,Enabled
Test-NetConnection 172.16.77.10 -Port 80
```

Confirm Sysmon remains operational, security controls remain enabled, and Ubuntu's intended service remains reachable.

![Final Windows Defender, firewall profiles and Sysmon service verification](../../images/10-incident-investigation/windows-final-security-posture-verification.png)

On Debian:

```bash
systemctl is-active rsyslog
sudo ss -lntp | grep ':514'
```

On Kali (external adapter only):

```bash
ip -br addr
ip route get 172.16.77.10
ping -c 4 192.168.50.1
ping -c 4 172.16.77.10
```

The original WAN ICMP rule should permit the firewall ping but protected Ubuntu should remain unreachable from Kali under the WAN policy. If you used a temporary Kali management adapter, disable it before these checks.

On OPNsense:

```sh
ifconfig -l
netstat -rn -f inet
```

Confirm isolation remains intact and neither a temporary NAT interface nor an internet default route is present.

### Final verification checklist

- [ ] Simulator execution, process, file, registry and network evidence documented.
- [ ] Firewall pass and matching Suricata alert correlated with endpoint telemetry.
- [ ] HTTP response observed on Kali.
- [ ] Timeline and simulated indicators documented with limitations.
- [ ] Targeted connection block validated.
- [ ] Generated training files and non-executing registry markers removed.
- [ ] EX10 firewall rules and custom Suricata configuration removed.
- [ ] Kali listener stopped; logs retained.
- [ ] Windows security controls, Sysmon, NTP and centralized syslog retained.
- [ ] Simulator executable and source files retained for future exercises.
- [ ] All lab VMs remain isolated.

The operational baseline is restored; historical telemetry, the retained simulator, and legitimate provisioning changes are intentionally preserved.

## References

- [Microsoft Sysinternals — Sysmon](https://learn.microsoft.com/en-us/sysinternals/downloads/sysmon)
- [Microsoft — Windows Time Service tools and settings](https://learn.microsoft.com/en-us/windows-server/networking/windows-time-service/Windows-Time-Service-Tools-and-Settings)
- [OPNsense — Intrusion Detection and Prevention](https://docs.opnsense.org/manual/ips.html)
- [OPNsense — Firewall logging](https://docs.opnsense.org/manual/logging_firewall.html)

---

Return to the [Exercise 10 README](README.md), review the [prerequisite knowledge](10-prerequisite-knowledge.md), or return to the [project README](../../README.md).
ading 10-walkthrough (1).md…]()
