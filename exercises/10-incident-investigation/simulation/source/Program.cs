
// Exercise 10 - Benign Security Incident Simulator
// Cyber Defense Training Environment
// Intended exclusively for an isolated training environment.

using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Win32;

internal class Program
{
    private static readonly string ArtifactDirectory =
        @"C:\Lab\IncidentArtifacts";

    private static readonly string RegistryPath =
        @"Software\NetworkSecurityLab\EX10";

    private static async Task Main()
    {
        Console.WriteLine("EX10 - Security Incident Simulator");
        Console.WriteLine("Benign training simulation");
        Console.WriteLine($"Started: {DateTime.UtcNow:O}");

        CreateChildProcess();

        await Task.Delay(2000);

        CreateFileArtifacts();

        await Task.Delay(2000);

        CreateRegistryArtifacts();

        await Task.Delay(2000);

        await SimulateNetworkActivity();

        Console.WriteLine($"Completed: {DateTime.UtcNow:O}");
    }

    // Generate harmless child process telemetry.
    private static void CreateChildProcess()
    {
        Console.WriteLine("[1] Generating process activity");

        using Process? process = Process.Start(
            new ProcessStartInfo
            {
                FileName = Path.Combine(
                    Environment.SystemDirectory, "cmd.exe"),
                Arguments = "/c echo EX10 Training Simulation",
                UseShellExecute = false
            });

        process?.WaitForExit();
    }

    // Generate fabricated training files.
    private static void CreateFileArtifacts()
    {
        Console.WriteLine("[2] Creating training artifacts");

        Directory.CreateDirectory(ArtifactDirectory);

        File.WriteAllText(
            Path.Combine(ArtifactDirectory, "simulation.txt"),
            "EX10 - Benign incident simulation artifact");

        File.WriteAllText(
            Path.Combine(ArtifactDirectory, "training-record.txt"),
            "RecordID: EX10-001\n" +
            "Classification: FABRICATED TRAINING DATA\n" +
            "Status: Simulation Only");
    }

    // Create registry markers without configuring persistence.
    private static void CreateRegistryArtifacts()
    {
        Console.WriteLine("[3] Creating registry markers");

        using RegistryKey? key =
            Registry.CurrentUser.CreateSubKey(RegistryPath);

        key?.SetValue(
            "SimulationStatus",
            "EX10-Training",
            RegistryValueKind.String);

        key?.SetValue(
            "PersistenceSimulation",
            "Non-Executing Marker",
            RegistryValueKind.String);
    }

    // Generate a fixed, benign HTTP request.
    // No files or system information are transmitted.
    // No instructions are retrieved or executed.
    private static async Task SimulateNetworkActivity()
    {
        Console.WriteLine("[4] Generating lab network activity");

        using HttpClientHandler handler = new()
        {
            AllowAutoRedirect = false,
            UseProxy = false
        };

        using HttpClient client = new(handler)
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        try
        {
            using HttpResponseMessage response =
                await client.GetAsync(
                    "http://192.168.50.10:8080/EX10-training");

            Console.WriteLine(
                $"HTTP status: {(int)response.StatusCode}");
        }
        catch (HttpRequestException)
        {
            Console.WriteLine("Lab endpoint unavailable.");
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine("Lab connection timed out.");
        }
    }
}
