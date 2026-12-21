# EX10 — Security Incident Simulator

## Overview

The EX10 Security Incident Simulator is a benign C# console application developed for Exercise 10 of the Cyber Defense Training Environment. It generates controlled endpoint and network activity for practicing security monitoring, event correlation, incident investigation, and response within an isolated virtual lab.

The simulator is not actual malware. Participants may develop and compile the application themselves or use the optional precompiled executable.

## Simulated Activity

| Activity | Description |
| --- | --- |
| Process execution | Launches `cmd.exe` to display a harmless training message. |
| File activity | Creates or overwrites `simulation.txt` and `training-record.txt` in `C:\Lab\IncidentArtifacts`. |
| Registry modification | Creates or updates non-executing markers under `HKCU\Software\NetworkSecurityLab\EX10`. |
| Network communication | Sends an HTTP GET request to `http://192.168.50.10:8080/EX10-training`. |

The application records UTC start and completion timestamps and introduces two-second delays between activity stages to support event correlation. It disables HTTP redirects and proxy usage and applies a five-second HTTP timeout.

## Safety and Intended Use

Use this application exclusively within the isolated training environment described in this project. Do not execute it on production systems or your personal host computer.

The simulator does not establish functional persistence, collect credentials, transmit training files, execute remote instructions, or disable security controls. It does modify local files and registry values; repeated executions overwrite the same training artifacts.

## Obtaining the Simulator

### Option A — Develop and Compile from Source

The [source directory](source/) contains the C# implementation, project configuration, and NuGet configuration. The project targets .NET 10.0 for Windows and declares no external NuGet package dependencies. The supplied `NuGet.Config` clears package sources to support offline builds when the required SDK and runtime packs are already installed.

Follow the development and publishing instructions in the [Exercise 10 walkthrough](../10-walkthrough.md).

### Option B — Download the Precompiled Executable

1. Download `EX10-Incident-Simulator.zip` and `SHA256SUMS.txt` from the [EX10 Security Incident Simulator — v1.0.0 release](https://github.com/MetroidSmoothie/Cyber-Defense-Training-Environment/releases/tag/ex10-simulator-v1.0.0).
2. Extract the archive within the isolated Windows lab VM.
3. Verify the extracted executable's SHA-256 checksum before execution.
4. Complete the applicable endpoint monitoring and network infrastructure prerequisites in the [Exercise 10 walkthrough](../10-walkthrough.md).

The precompiled executable is intended for 64-bit Windows and was prepared as a self-contained, single-file distribution. The .NET SDK is not intended to be required for this option. Execution on a system without a separately installed .NET runtime has not been independently validated.

## Integrity Verification

From the directory containing the extracted executable, run the following PowerShell command:

```powershell
Get-FileHash .\EX10-Incident-Simulator.exe -Algorithm SHA256
```

Compare the resulting hash against [SHA256SUMS.txt](SHA256SUMS.txt).

Expected SHA-256:

```text
DB45F55922D3938291E4F40E0AEC034EC4A5FBD6D91C8ACF770A8D8FF5C8DB0D
```

If the hashes do not match, do not execute the downloaded file. The checksum applies to the extracted executable, not the ZIP archive. A locally rebuilt executable may have a different hash.

## Exercise Instructions

Refer to the [Exercise 10 overview](../README.md) and [walkthrough](../10-walkthrough.md) for environment preparation, simulator execution, endpoint and network investigation, incident response, and artifact cleanup.
