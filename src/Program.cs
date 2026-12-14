// Salva e Installa Driver
// Copyright (C) 2026 Lorizio Stefano
// Licenza: GNU General Public License v3.0 - vedi il file LICENSE

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Salva e Installa Driver")]
[assembly: AssemblyDescription("Backup e installazione dei driver di Windows")]
[assembly: AssemblyProduct("Salva e Installa Driver")]
[assembly: AssemblyCompany("Lory")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace SalvaInstallaDriver
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            int exitCode;
            if (TryRunCli(args, out exitCode)) return exitCode;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static bool TryRunCli(string[] args, out int exitCode)
        {
            exitCode = 0;
            if (args == null || args.Length == 0) return false;
            string command = args[0].ToLowerInvariant();
            if (command == "--elevated") return false;

            if (command == "--help" || command == "-h" || command == "/?")
            {
                EnsureConsole();
                PrintHelp();
                return true;
            }
            if (command == "--version" || command == "-v")
            {
                EnsureConsole();
                Console.WriteLine("Salva e Installa Driver 1.0");
                return true;
            }
            if (command == "--list")
            {
                EnsureConsole();
                return RunList(out exitCode);
            }
            if (command == "--selftest")
            {
                EnsureConsole();
                string report = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "salva_installa_driver_selftest.txt");
                exitCode = RunSelfTest(report);
                return true;
            }
            if (command == "--backup")
            {
                EnsureConsole();
                return RunBackup(args, out exitCode);
            }
            if (command == "--install")
            {
                EnsureConsole();
                return RunInstall(args, out exitCode);
            }
            if (command.StartsWith("--"))
            {
                EnsureConsole();
                Console.WriteLine("Comando non riconosciuto. Usa --help.");
                exitCode = 2;
                return true;
            }
            return false;
        }

        private static bool RunList(out int exitCode)
        {
            exitCode = 0;
            try
            {
                List<DriverInfo> drivers = DriverService.Enumerate();
                Console.WriteLine("Driver\tINF originale\tProduttore\tClasse\tVersione\tFirmatario");
                foreach (DriverInfo driver in drivers)
                {
                    Console.WriteLine(driver.Published + "\t" + driver.Original + "\t" + driver.Provider + "\t" + driver.ClassName + "\t" + driver.Version + "\t" + driver.Signer);
                }
                Console.WriteLine(drivers.Count.ToString() + " driver");
            }
            catch (Exception error)
            {
                Console.WriteLine("ERRORE: " + error.Message);
                exitCode = 1;
            }
            return true;
        }

        private static bool RunBackup(string[] args, out int exitCode)
        {
            exitCode = 0;
            string destination = args.Length > 1 ? args[1] : "";
            bool zip = args.Any(delegate(string value) { return string.Equals(value, "--zip", StringComparison.OrdinalIgnoreCase); });
            if (destination.Length == 0)
            {
                Console.WriteLine("Uso: SalvaInstallaDriver.exe --backup <cartella> [--zip]");
                exitCode = 2;
                return true;
            }
            try
            {
                List<DriverInfo> drivers = DriverService.Enumerate();
                BackupResult result = BackupService.Create(drivers, destination, zip, Console.WriteLine);
                Console.WriteLine("Salvati: " + result.Saved.ToString() + ", non riusciti: " + result.Failed.ToString());
                Console.WriteLine("Cartella: " + result.Folder);
                if (!string.IsNullOrEmpty(result.ZipPath)) Console.WriteLine("ZIP: " + result.ZipPath);
                exitCode = result.Failed == 0 ? 0 : 1;
            }
            catch (Exception error)
            {
                Console.WriteLine("ERRORE: " + error.Message);
                exitCode = 1;
            }
            return true;
        }

        private static bool RunInstall(string[] args, out int exitCode)
        {
            exitCode = 0;
            string folder = args.Length > 1 ? args[1] : "";
            bool confirmed = args.Any(delegate(string value) { return string.Equals(value, "--yes", StringComparison.OrdinalIgnoreCase); });
            if (folder.Length == 0)
            {
                Console.WriteLine("Uso: SalvaInstallaDriver.exe --install <cartella> --yes");
                exitCode = 2;
                return true;
            }
            if (!confirmed)
            {
                Console.WriteLine("Per sicurezza aggiungi --yes per confermare l'installazione dei driver.");
                exitCode = 2;
                return true;
            }
            if (!Elevation.IsAdmin())
            {
                Console.WriteLine("ERRORE: l'installazione richiede i privilegi di amministratore.");
                exitCode = 5;
                return true;
            }
            try
            {
                InstallResult result = InstallService.Install(folder, Console.WriteLine);
                Console.WriteLine("Installati: " + result.Installed.ToString() + ", errori: " + result.Failed.ToString());
                if (result.RebootRequired) Console.WriteLine("Riavvio richiesto.");
                exitCode = result.Failed == 0 ? 0 : 1;
            }
            catch (Exception error)
            {
                Console.WriteLine("ERRORE: " + error.Message);
                exitCode = 1;
            }
            return true;
        }

        private static int RunSelfTest(string reportPath)
        {
            List<string> lines = new List<string>();
            bool ok = true;
            string tempRoot = Path.Combine(Path.GetTempPath(), "SalvaInstallaDriverTest_" + System.Diagnostics.Process.GetCurrentProcess().Id.ToString());
            lines.Add("SELFTEST Salva e Installa Driver");
            lines.Add("Data: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            lines.Add("Amministratore: " + (Elevation.IsAdmin() ? "sì" : "no"));
            lines.Add("pnputil: " + DriverService.PnputilPath);
            try
            {
                List<DriverInfo> drivers = DriverService.Enumerate();
                lines.Add("Driver trovati: " + drivers.Count.ToString());
                if (drivers.Count == 0) ok = false;
                int missing = 0;
                foreach (DriverInfo driver in drivers)
                {
                    if (string.IsNullOrEmpty(driver.Published) || string.IsNullOrEmpty(driver.Original) || string.IsNullOrEmpty(driver.Provider) || string.IsNullOrEmpty(driver.ClassName) || string.IsNullOrEmpty(driver.Version)) missing++;
                }
                lines.Add("Record con campi mancanti: " + missing.ToString());
                if (missing > 0) ok = false;
                foreach (DriverInfo driver in drivers.Take(3))
                {
                    lines.Add("  " + driver.Published + " | " + driver.Original + " | " + driver.Provider + " | " + driver.ClassName + " | " + driver.Version);
                }

                Directory.CreateDirectory(tempRoot);
                string csvPath = Path.Combine(tempRoot, "test.csv");
                DriverCsv.Write(csvPath, drivers.Take(3));
                string[] csvLines = File.ReadAllLines(csvPath);
                bool csvOk = csvLines.Length >= 2 && csvLines[0].Contains("Driver;");
                lines.Add("CSV: " + (csvOk ? "OK" : "ERRORE"));
                if (!csvOk) ok = false;

                string zipFolder = Path.Combine(tempRoot, "zipfolder");
                Directory.CreateDirectory(zipFolder);
                File.WriteAllText(Path.Combine(zipFolder, "test.txt"), "ok");
                string zipPath = Path.Combine(tempRoot, "test.zip");
                ZipFile.CreateFromDirectory(zipFolder, zipPath, CompressionLevel.Optimal, false);
                int entries = 0;
                using (ZipArchive archive = ZipFile.OpenRead(zipPath))
                {
                    entries = archive.Entries.Count;
                }
                lines.Add("ZIP: " + (File.Exists(zipPath) && entries > 0 ? "OK" : "ERRORE") + " (" + entries.ToString() + " elementi)");
                if (!File.Exists(zipPath) || entries == 0) ok = false;

                BackupResult testBackup = BackupService.Create(new List<DriverInfo> { drivers[0] }, Path.Combine(tempRoot, "backup"), false, null);
                int backupFiles = Directory.Exists(testBackup.Folder) ? Directory.GetFiles(testBackup.Folder, "*", SearchOption.AllDirectories).Length : 0;
                bool backupOk = testBackup.Saved == 1 && backupFiles > 0;
                lines.Add("Backup di prova: " + (backupOk ? "OK" : "ERRORE") + " (" + backupFiles.ToString() + " file)");
                if (!backupOk) ok = false;

                if (!Elevation.IsAdmin())
                {
                    bool installGuard = false;
                    try
                    {
                        InstallService.Install(tempRoot, null);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        installGuard = true;
                    }
                    lines.Add("Blocco installazione senza admin: " + (installGuard ? "OK" : "ERRORE"));
                    if (!installGuard) ok = false;
                }
                else
                {
                    lines.Add("Test del blocco amministratore per l'installazione: saltato (sessione elevata).");
                }
            }
            catch (Exception error)
            {
                lines.Add("ERRORE: " + error.Message);
                ok = false;
            }
            finally
            {
                try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true); } catch { }
            }
            lines.Add(ok ? "ESITO: OK" : "ESITO: ERRORE");
            string report = string.Join(Environment.NewLine, lines.ToArray());
            try
            {
                string directory = Path.GetDirectoryName(Path.GetFullPath(reportPath));
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(reportPath, report + Environment.NewLine, new UTF8Encoding(true));
            }
            catch (Exception error)
            {
                Console.WriteLine("Impossibile scrivere il report: " + error.Message);
            }
            Console.WriteLine(report);
            Console.WriteLine("Report: " + reportPath);
            return ok ? 0 : 1;
        }

        private static void PrintHelp()
        {
            Console.WriteLine("Salva e Installa Driver 1.0");
            Console.WriteLine();
            Console.WriteLine("Uso grafico: avvia SalvaInstallaDriver.exe");
            Console.WriteLine();
            Console.WriteLine("Comandi:");
            Console.WriteLine("  --list                         Elenca i driver installati");
            Console.WriteLine("  --backup <cartella> [--zip]    Salva tutti i driver");
            Console.WriteLine("  --install <cartella> --yes     Installa i driver da un backup (richiede admin)");
            Console.WriteLine("  --selftest [report.txt]        Verifica lettura, CSV e ZIP senza modificare i driver");
            Console.WriteLine("  --version                      Mostra la versione");
            Console.WriteLine();
            Console.WriteLine("La modalità grafica permette di selezionare i singoli driver.");
        }

        private static void EnsureConsole()
        {
            try
            {
                if (GetConsoleWindow() == IntPtr.Zero)
                {
                    if (!AttachConsole(-1)) AllocConsole();
                }
                Console.OutputEncoding = new UTF8Encoding(false);
                Stream stdout = Console.OpenStandardOutput();
                StreamWriter writer = new StreamWriter(stdout, new UTF8Encoding(false));
                writer.AutoFlush = true;
                Console.SetOut(writer);
                Stream stderr = Console.OpenStandardError();
                StreamWriter errorWriter = new StreamWriter(stderr, new UTF8Encoding(false));
                errorWriter.AutoFlush = true;
                Console.SetError(errorWriter);
            }
            catch
            {
            }
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern IntPtr GetConsoleWindow();

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool AllocConsole();
    }
}
