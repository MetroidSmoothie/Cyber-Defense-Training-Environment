# Exercise 7 — Suricata IDS & Detection Engineering

This walkthrough demonstrates passive intrusion detection, signature analysis, environmental tuning, and custom detection development. Complete the [Lab Environment Setup](../../Lab%20Environment%20Setup.md) and review the [prerequisite knowledge](prerequisite-knowledge.md).

## Task 1 — Establish IDS Monitoring Baseline

Temporarily enable Kali Adapter 2 on the VirtualBox internal network `PFSense Network`. Confirm it receives a LAN address using `ip -br addr`. If the management interface is `eth1`, run:

```bash
sudo ip route replace 172.16.77.1/32 dev eth1
```

This host-specific route directs management traffic to OPNsense through the LAN adapter. Disable this adapter before external security testing to avoid bypassing the firewall.

Access `https://172.16.77.1` and navigate to **Services → Intrusion Detection → Administration → Settings**.

Verify IDS is disabled, capture mode is **PCAP live mode (IDS)**, interface is WAN, promiscuous mode is unchecked, and syslog options are disabled. Leave the pattern matcher and log rotation settings unchanged.

![Initial IDS settings](../../images/07-suricata-ids/opnsense-ids-baseline.png)

## Task 2 — Enable and Configure Suricata

Check **Enabled**, retain WAN and PCAP live mode, and click **Apply**. Passive IDS monitoring generates alerts without directly blocking matching packets.

![IDS enabled](../../images/07-suricata-ids/opnsense-ids-enabled.png)

## Task 3 — Configure Intrusion Detection Rules

### Temporary internet access (if rulesets are not already installed)

Shut down OPNsense. Enable VirtualBox Adapter 3 in NAT mode with Cable Connected checked and no port forwarding. Do not change the original adapters. Start OPNsense.

```sh
ifconfig -l
ifconfig em2
```

Confirm the new interface (observed as `em2`). In **Interfaces → Assignments**, add it, then configure it as follows:

| Setting | Value |
|---|---|
| Enabled | Checked |
| Description | TEMP_NAT |
| Device | em2 |
| Lock | Unchecked |
| IPv4 configuration | DHCP |
| IPv6 configuration | None |
| Block private/bogon networks | Unchecked |
| Other settings | Defaults |

Save and apply. Verify the assigned address and routing table:

```sh
ifconfig em2
netstat -rn -f inet
cat /var/db/dhclient.leases.em2
```

The observed NAT address was `10.0.4.15/24` and DHCP advertised router `10.0.4.2`. If no default route exists, add a temporary route using the router from your lease:

```sh
route add default 10.0.4.2
fetch -o /dev/null https://rules.emergingthreats.net/
```

`fetch -o /dev/null` tests HTTPS retrieval while discarding the downloaded content. Successful retrieval verifies hostname resolution and HTTPS connectivity; a failed ICMP ping alone does not establish that HTTPS is unavailable.

### Download rulesets

Under **Intrusion Detection → Administration → Download**, select and enable:

- emerging-scan
- emerging-policy
- emerging-web_server
- emerging-attack_response

Click **Download & Update Rules**. Open the Rules tab and verify signatures are present. Some signatures are disabled by default.

![Installed rules](../../images/07-suricata-ids/opnsense-ids-installed-rules.png)

Confirm Settings changes have been applied, then verify the service:

```sh
service suricata status
pgrep -lf suricata
```

`pgrep -lf` searches full command lines and displays matching process information. The observed process used `--pcap=em0`, confirming WAN monitoring.

![Suricata running](../../images/07-suricata-ids/opnsense-suricata-service-status.png)

### Restore isolation before testing

If the temporary default route remains, remove it using the actual NAT gateway:

```sh
netstat -rn -f inet
route delete default 10.0.4.2
```

![Temporary route removal](../../images/07-suricata-ids/opnsense-temporary-default-route-removal.png)

Under **Interfaces → Assignments**, delete TEMP_NAT and apply. Only WAN and LAN should remain assigned.

![Temporary interface removed](../../images/07-suricata-ids/opnsense-temporary-interface-removed.png)

Shut down OPNsense (`shutdown -p now`), disable VirtualBox Adapter 3, and restart. Verify:

```sh
ifconfig -l
netstat -rn -f inet
service suricata status
```

Confirm `em2` and the default route are absent, both original lab networks remain, and Suricata is running.

![Isolation restored](../../images/07-suricata-ids/opnsense-ids-network-isolation-restored.png)

## Task 4 — Generate Suspicious Traffic and Identify a Detection Gap

### Inspect an existing signature

In the Rules tab, search for SID `2000537` (ET SCAN NMAP -sS window 2048). SID is the signature identifier. Examine the raw source rule and network variables from the OPNsense shell:

```sh
grep 'sid:2000537;' /usr/local/etc/suricata/rules/emerging-scan.rules
grep -E 'HOME_NET:|EXTERNAL_NET:' /usr/local/etc/suricata/suricata.yaml
```

![Signature and network variables](../../images/07-suricata-ids/opnsense-nmap-signature-details.png)

| Rule component | Meaning |
|---|---|
| `alert tcp` | Alert on matching TCP traffic |
| `$EXTERNAL_NET any -> $HOME_NET any` | External source to protected destination, any ports |
| `fragbits:!D` | Don't Fragment flag not set |
| `dsize:0` | No transport payload |
| `flags:S,12` | SYN, ignoring specified reserved/ECN bits |
| `ack:0` | Acknowledgment number zero |
| `window:2048` | Advertised TCP window field equals 2048 |
| `threshold:type both, track by_dst, count 1, seconds 60` | One alert per destination per tracking interval of 60 seconds |
| `classtype:attempted-recon` | Attempted reconnaissance classification |
| `sid:2000537; rev:8` | Signature ID and revision |

### Tune the protected network

The initial HOME_NET includes `192.168.0.0/16`, `10.0.0.0/8`, and `172.16.0.0/12`. Both Kali and Ubuntu are therefore classified as internal, preventing the external-to-internal signature from matching.

Under Settings → Advanced Mode, replace Home networks with `172.16.77.0/24` and apply.

![Protected network configuration](../../images/07-suricata-ids/opnsense-ids-home-network-configuration.png)

```sh
grep -E 'HOME_NET:|EXTERNAL_NET:' /usr/local/etc/suricata/suricata.yaml
service suricata status
```

Expected HOME_NET is `[172.16.77.0/24]`; EXTERNAL_NET is `!$HOME_NET`. The exclamation mark negates the protected network. This change affects detection scope, not firewall enforcement.

![Network variables verified](../../images/07-suricata-ids/opnsense-ids-network-variable-verification.png)

### Test the SYN signature

Enable SID 2000537 in the Rules tab, retain Alert, and apply.

![SYN signature enabled](../../images/07-suricata-ids/opnsense-nmap-signature-enabled.png)

Verify the generated rule rather than the downloaded source file:

```sh
grep 'sid:2000537;' /usr/local/etc/suricata/opnsense.rules/emerging-scan.rules
service suricata status
```

Disable Kali Adapter 2. On Kali:

```bash
ip route get 172.16.77.10
sudo nmap -Pn -sS -p 22,80,443 172.16.77.10
```

Confirm the route uses `192.168.50.1 dev eth0`. `-Pn` skips host discovery, `-sS` performs a SYN scan, and `-p` specifies ports. The original firewall policy should keep all three ports filtered.

![SYN scan](../../images/07-suricata-ids/kali-ids-reconnaissance-scan.png)

Restore temporary management connectivity and inspect Alerts. In the observed test, no alert was generated.

### Investigate the detection gap

On OPNsense, start a capture:

```sh
tcpdump -i em0 -nn -v -c 6 'src host 192.168.50.10 and dst host 172.16.77.10 and tcp'
```

`-v` increases verbosity; `-c 6` stops after six packets. If fewer arrive, stop with Ctrl+C. Disable Kali Adapter 2 and repeat the SYN scan.

![Packet comparison](../../images/07-suricata-ids/opnsense-nmap-signature-packet-comparison.png)

| Characteristic | Rule requires | Observed |
|---|---|---|
| TCP flags | SYN | `[S]` |
| IPv4 DF | Not set | `flags [none]` |
| Payload | 0 | `length 0` |
| TCP window | 2048 | **1024** |

The window mismatch alone prevents a match. The capture establishes that traffic reached WAN, not independently that Suricata processed it. An enabled signature does not guarantee coverage of every implementation of a scanning tool.

## Task 5 — Validate and Investigate an Existing IDS Signature

Inspect available reconnaissance signatures:

```sh
grep -i 'nmap' /usr/local/etc/suricata/rules/emerging-scan.rules
```

`-i` ignores case. SID 2000538 (ET SCAN NMAP -sA (1)) requires ACK flags and a window of 1024, making it a candidate for a different scan type.

Disable SID 2000537, enable SID 2000538 with Alert, and apply.

![ACK signature enabled](../../images/07-suricata-ids/opnsense-ack-scan-signature-enabled.png)

```sh
grep 'sid:2000538;' /usr/local/etc/suricata/opnsense.rules/emerging-scan.rules
grep 'default-rule-path:' /usr/local/etc/suricata/suricata.yaml
```

The generated rule should begin with `alert`, not `#alert`. The `rules/` directory contains downloaded source rules; `opnsense.rules/` contains generated rules reflecting configured overrides.

![ACK signature verification](../../images/07-suricata-ids/opnsense-ack-scan-signature-verification.png)

Disable Kali Adapter 2 and run:

```bash
ip route get 172.16.77.10
sudo nmap -Pn -sA -p 22,80,443 172.16.77.10
```

`-sA` performs an ACK scan, assessing filtering rather than whether ports are open or closed.

![ACK scan](../../images/07-suricata-ids/kali-ids-ack-scan.png)

Restore management connectivity and open Alerts. Locate SID 2000538.

![ACK detection](../../images/07-suricata-ids/opnsense-ack-scan-detection-alert.png)

Open the alert details.

![ACK alert details](../../images/07-suricata-ids/opnsense-ack-scan-alert-details.png)

| Field | Observed value |
|---|---|
| Timestamp | 2026-11-28 11:44:55 EST |
| SID | 2000538 |
| Message | ET SCAN NMAP -sA (1) |
| Protocol | TCP |
| Source | 192.168.50.10:44697 |
| Destination | 172.16.77.10:443 |
| Interface | WAN |
| Configured action | Alert |

Destination port 443 does not prove HTTPS was running or a session was established. Alert thresholding can produce one alert from multiple matching packets. An IDS alert does not establish malicious intent or successful firewall traversal.

## Task 6 — Develop and Validate a Custom Detection Signature

### Create the local rule

The User defined GUI does not expose TCP flags or window matching. Use a native rule file instead. Check for SID conflicts:

```sh
grep -R 'sid:1000001;' /usr/local/etc/suricata/
```

No output is expected; choose a different unused local SID if a conflict exists. Create the file:

```sh
vi /usr/local/etc/suricata/local-recon.rules
```

Press `i`, enter the following as one line, then Esc and `:wq` to save:

```text
alert tcp $EXTERNAL_NET any -> $HOME_NET any (msg:"LOCAL Possible TCP SYN Scan"; fragbits:!D; dsize:0; flags:S,12; ack:0; window:1024; threshold:type both, track by_dst, count 1, seconds 60; classtype:attempted-recon; sid:1000001; rev:1;)
```

This retains the original packet criteria except for the observed window size. The local message describes a possible scan rather than asserting malicious intent.

```sh
suricata -T -c /usr/local/etc/suricata/suricata.yaml -S /usr/local/etc/suricata/local-recon.rules
echo $status
```

`-T` tests configuration, `-c` specifies the YAML, and `-S` loads the specified rule file exclusively. In the OPNsense C-style shell, `$status` is the preceding command's exit code. Enter the commands separately. Exit code 0 indicates successful validation.

![Custom signature validation](../../images/07-suricata-ids/opnsense-custom-signature-validation.png)

### Integrate the custom ruleset

Inspect the existing configuration:

```sh
cat /usr/local/etc/suricata/installed_rules.yaml
cat /usr/local/etc/suricata/conf.d/README
grep -A 15 'include_files' /usr/local/opnsense/service/templates/OPNsense/IDS/suricata.yaml
```

The installed template includes YAML files from `conf.d` after `installed_rules.yaml`. Do not edit the generated YAML or third-party rules. Create:

```sh
vi /usr/local/etc/suricata/conf.d/local-recon.yaml
```

```yaml
%YAML 1.1
---
rule-files:
  - OPNsense.rules
  - emerging-attack_response.rules
  - emerging-policy.rules
  - emerging-scan.rules
  - emerging-web_server.rules
  - /usr/local/etc/suricata/local-recon.rules
```

Use spaces, not tabs, for YAML indentation. The list above reflects the five existing files in this lab; preserve the actual installed list if it differs. Redefining `rule-files` replaces the list, so future ruleset additions require updating this override.

```sh
suricata -T -v -c /usr/local/etc/suricata/suricata.yaml --include /usr/local/etc/suricata/conf.d/local-recon.yaml
echo $status
```

`--include` explicitly includes the custom YAML for this test. Unlike `-S`, this tests the combined configuration. Informational messages about `rule-files` being redefined are expected. Verify exit code 0.

![Combined ruleset validation](../../images/07-suricata-ids/opnsense-custom-ruleset-validation.png)

Regenerate the managed configuration explicitly:

```sh
configctl template reload OPNsense/IDS
grep -A 10 '^include:' /usr/local/etc/suricata/suricata.yaml
suricata -T -v -c /usr/local/etc/suricata/suricata.yaml
echo $status
```

Confirm both YAML files appear in the include list and the test returns 0 without an explicit `--include`. In this lab, clicking Apply alone did not produce the inclusion; the template reload did. The exact reason was not established.

![Automatic inclusion](../../images/07-suricata-ids/opnsense-custom-configuration-integration.png)

```sh
service suricata restart
service suricata status
pgrep -lf suricata
```

Confirm WAN monitoring. OPNsense may display a manual configuration overrides notification while the custom YAML is present. The configuration test alone does not prove the live rule matches traffic.

### Positive detection test

Disable Kali Adapter 2 and run:

```bash
ip route get 172.16.77.10
sudo nmap -Pn -sS -p 22,80,443 172.16.77.10
```

![Custom signature SYN scan](../../images/07-suricata-ids/kali-custom-signature-syn-scan.png)

Restore management connectivity and inspect Alerts. The observed event was SID 1000001, LOCAL Possible TCP SYN Scan, from Kali to Ubuntu TCP 80 on WAN, action allowed. This action refers to the IDS, not the firewall.

![Custom detection alert](../../images/07-suricata-ids/opnsense-custom-signature-detection-alert.png)

### Negative detection test

Wait at least 60 seconds after the previous scan to avoid confusing threshold suppression with a nonmatch. Disable Kali Adapter 2 and run:

```bash
ping -c 4 192.168.50.1
sudo nmap -Pn -sA -p 22,80,443 172.16.77.10
```

![Negative test traffic](../../images/07-suricata-ids/kali-custom-signature-negative-test.png)

Restore management connectivity. Review alerts for the test time window without deleting earlier evidence. A new SID 2000538 alert was observed, with no new SID 1000001 in the displayed window.

![Negative test validation](../../images/07-suricata-ids/opnsense-custom-signature-negative-validation.png)

ICMP differs in protocol and destination network; ACK differs in TCP flags. The independent ACK alert demonstrates continued detection activity. Legitimate SYN packets can share the custom rule's criteria, and other scans can use different window sizes. Thresholding limits alert frequency rather than proving a multiport scan. These tests establish behavior for selected traffic, not a measured false-positive rate or comprehensive coverage.

## Task 7 — Restore Lab Baseline

Remove the exercise-specific YAML and rule file, then regenerate configuration:

```sh
rm /usr/local/etc/suricata/conf.d/local-recon.yaml
rm /usr/local/etc/suricata/local-recon.rules
configctl template reload OPNsense/IDS
ls -la /usr/local/etc/suricata/conf.d/
grep -A 10 '^include:' /usr/local/etc/suricata/suricata.yaml
```

Confirm only the original README remains in `conf.d` and only `installed_rules.yaml` is included.

![Custom configuration removed](../../images/07-suricata-ids/opnsense-custom-configuration-removed.png)

In Rules, verify SIDs 2000536, 2000537, and 2000538 are disabled and apply. Restore the original Home networks in Settings → Advanced Mode: `192.168.0.0/16`, `10.0.0.0/8`, `172.16.0.0/12`. Apply and verify:

```sh
grep -E 'HOME_NET:|EXTERNAL_NET:' /usr/local/etc/suricata/suricata.yaml
```

![Original variables restored](../../images/07-suricata-ids/opnsense-ids-network-variables-restored.png)

Uncheck Enabled in IDS Settings and apply. Verify the service is stopped:

```sh
service suricata status
pgrep -lf suricata
```

![Suricata stopped](../../images/07-suricata-ids/opnsense-suricata-service-stopped.png)

Verify network isolation:

```sh
ifconfig -l
netstat -rn -f inet
```

Confirm WAN and LAN routes are present on `em0` and `em1`, respectively, with no `em2` or IPv4 default route.

![OPNsense baseline restored](../../images/07-suricata-ids/opnsense-ids-baseline-restored.png)

Disable Kali Adapter 2 and run:

```bash
ip -br addr
ip route
ip route get 172.16.77.10
ping -c 4 192.168.50.1
sudo nmap -Pn -sS -p 22,80,443 172.16.77.10
```

The observed results show only the external adapter, the original static route through OPNsense, four successful ICMP replies, and all three ports filtered.

![Kali baseline restored](../../images/07-suricata-ids/kali-ids-baseline-restored.png)

Retain downloaded rulesets and historical alerts. The operational baseline is restored; the filesystem is not identical to its pre-exercise state.

---

Return to the [Exercise 07 README](README.md).
[07-walkthrough.md](https://github.com/user-attachments/files/35625249/07-walkthrough.md)

