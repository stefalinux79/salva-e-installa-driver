// Salva e Installa Driver
// Copyright (C) 2026 Lorizio Stefano
// Licenza: GNU General Public License v3.0 - vedi il file LICENSE

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SalvaInstallaDriver
{
    public sealed class DriverInfo
    {
        public bool Selected { get; set; }
        public string Published { get; set; }
        public string Original { get; set; }
        public string Provider { get; set; }
        public string ClassName { get; set; }
        public string ClassGuid { get; set; }
        public string Version { get; set; }
        public string Signer { get; set; }

        public DriverInfo()
        {
            Published = "";
            Original = "";
            Provider = "";
            ClassName = "";
            ClassGuid = "";
            Version = "";
            Signer = "";
        }
    }

    public sealed class CommandResult
    {
        public int ExitCode { get; private set; }
        public string StdOut { get; private set; }
        public string StdErr { get; private set; }

        public CommandResult(int exitCode, string stdOut, string stdErr)
        {
            ExitCode = exitCode;
            StdOut = stdOut == null ? "" : stdOut;
            StdErr = stdErr == null ? "" : stdErr;
        }
    }

    public sealed class BackupResult
    {
        public string Folder { get; set; }
        public string ZipPath { get; set; }
        public int Saved { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; private set; }

        public BackupResult()
        {
            Folder = "";
            ZipPath = null;
            Errors = new List<string>();
        }
    }

    public sealed class InstallResult
    {
        public int Installed { get; set; }
        public int Failed { get; set; }
        public bool RebootRequired { get; set; }
        public List<string> Errors { get; private set; }

        public InstallResult()
        {
            Errors = new List<string>();
        }
    }

    public static class DriverService
    {
        public static readonly string PnputilPath = Path.Combine(Environment.SystemDirectory, "pnputil.exe");

        private static Encoding consoleEncoding;

        public static Encoding ConsoleEncoding
        {
            get
            {
                if (consoleEncoding == null)
                {
                    try
                    {
                        consoleEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                    }
                    catch
                    {
                        consoleEncoding = Encoding.Default;
                    }
                }
                return consoleEncoding;
            }
        }

        public static List<DriverInfo> Enumerate()
        {
            CommandResult result = Run(PnputilPath, "/enum-drivers", 120000, ConsoleEncoding);
            if (result.ExitCode != 0)
            {
                throw new InvalidOperationException("pnputil /enum-drivers non riuscito. " + FirstLine(result.StdErr + " " + result.StdOut));
            }
            List<DriverInfo> drivers = Parse(result.StdOut);
            drivers.Sort(delegate(DriverInfo a, DriverInfo b)
            {
                int byProvider = string.Compare(a.Provider, b.Provider, StringComparison.CurrentCultureIgnoreCase);
                if (byProvider != 0) return byProvider;
                return string.Compare(a.Published, b.Published, StringComparison.OrdinalIgnoreCase);
            });
            return drivers;
        }

        public static List<DriverInfo> Parse(string text)
        {
            List<DriverInfo> drivers = new List<DriverInfo>();
            if (string.IsNullOrEmpty(text)) return drivers;
            string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] blocks = Regex.Split(normalized, "\n[ \t]*\n");
            foreach (string block in blocks)
            {
                string[] lines = block.Split('\n');
                List<string> fields = new List<string>();
                foreach (string rawLine in lines)
                {
                    string line = rawLine.TrimEnd();
                    if (line.Trim().Length == 0) continue;
                    int colon = line.IndexOf(':');
                    if (colon >= 0)
                    {
                        string value = line.Substring(colon + 1).Trim();
                        fields.Add(value);
                    }
                    else if (fields.Count > 0)
                    {
                        fields[fields.Count - 1] = fields[fields.Count - 1] + " " + line.Trim();
                    }
                }
                if (fields.Count < 4) continue;
                string classGuid = "";
                for (int i = 0; i < fields.Count; i++)
                {
                    if (Regex.IsMatch(fields[i], "^\\{[0-9A-Fa-f-]{36}\\}$"))
                    {
                        classGuid = fields[i];
                        break;
                    }
                }
                fields.RemoveAll(delegate(string value)
                {
                    return Regex.IsMatch(value, "^\\{[0-9A-Fa-f-]{36}\\}$");
                });
                int start = fields.FindIndex(delegate(string value)
                {
                    return Regex.IsMatch(value, "^oem[0-9]+\\.inf$", RegexOptions.IgnoreCase);
                });
                if (start < 0) continue;
                List<string> values = fields.Skip(start).ToList();
                if (values.Count < 2) continue;
                DriverInfo info = new DriverInfo();
                info.Published = values[0];
                info.Original = values.Count > 1 ? values[1] : "";
                info.Provider = values.Count > 2 ? values[2] : "";
                info.ClassName = values.Count > 3 ? values[3] : "";
                info.ClassGuid = classGuid;
                info.Version = values.Count > 4 ? values[4] : "";
                info.Signer = values.Count > 5 ? values[5] : "";
                bool duplicate = drivers.Any(delegate(DriverInfo existing)
                {
                    return string.Equals(existing.Published, info.Published, StringComparison.OrdinalIgnoreCase);
                });
                if (!duplicate) drivers.Add(info);
            }
            return drivers;
        }

        public static CommandResult Run(string fileName, string arguments, int timeoutMs, Encoding encoding)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = fileName;
            info.Arguments = arguments;
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.StandardOutputEncoding = encoding;
            info.StandardErrorEncoding = encoding;

            using (Process process = new Process())
            {
                process.StartInfo = info;
                process.Start();
                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(timeoutMs))
                {
                    try { process.Kill(); } catch { }
                    return new CommandResult(-1, SafeResult(outputTask), "Timeout dell'operazione.");
                }
                process.WaitForExit();
                return new CommandResult(process.ExitCode, SafeResult(outputTask), SafeResult(errorTask));
            }
        }

        private static string SafeResult(Task<string> task)
        {
            try { return task.GetAwaiter().GetResult(); }
            catch { return ""; }
        }

        public static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] lines = text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length > 0) return lines[i].Trim();
            }
            return "";
        }
    }

    public static class DriverCsv
    {
        public static void Write(string path, IEnumerable<DriverInfo> drivers)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Driver;INF originale;Produttore;Classe;GUID classe;Versione;Firmatario");
            foreach (DriverInfo driver in drivers)
            {
                builder.AppendLine(string.Join(";", new string[]
                {
                    Escape(driver.Published),
                    Escape(driver.Original),
                    Escape(driver.Provider),
                    Escape(driver.ClassName),
                    Escape(driver.ClassGuid),
                    Escape(driver.Version),
                    Escape(driver.Signer)
                }));
            }
            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        }

        private static string Escape(string value)
        {
            if (value == null) return "";
            if (value.IndexOfAny(new char[] { ';', '"', '\r', '\n' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }

    public static class Elevation
    {
        public static bool IsAdmin()
        {
            using (System.Security.Principal.WindowsIdentity identity = System.Security.Principal.WindowsIdentity.GetCurrent())
            {
                System.Security.Principal.WindowsPrincipal principal = new System.Security.Principal.WindowsPrincipal(identity);
                return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
        }

        public static bool RelaunchElevated(string arguments)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo(Application.ExecutablePath, arguments);
                info.UseShellExecute = true;
                info.Verb = "runas";
                info.WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath);
                Process.Start(info);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public static class BackupService
    {
        public static BackupResult Create(IEnumerable<DriverInfo> selectedDrivers, string destinationRoot, bool createZip, Action<string> log)
        {
            List<DriverInfo> drivers = selectedDrivers.ToList();
            if (drivers.Count == 0)
            {
                throw new InvalidOperationException("Nessun driver selezionato.");
            }
            if (string.IsNullOrWhiteSpace(destinationRoot))
            {
                throw new InvalidOperationException("Scegli una cartella di destinazione.");
            }

            string root = Path.GetFullPath(destinationRoot);
            Directory.CreateDirectory(root);
            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string folder = Path.Combine(root, "Backup_" + stamp);
            int suffix = 1;
            while (Directory.Exists(folder))
            {
                suffix++;
                folder = Path.Combine(root, "Backup_" + stamp + "_" + suffix.ToString(CultureInfo.InvariantCulture));
            }
            Directory.CreateDirectory(folder);

            BackupResult result = new BackupResult();
            result.Folder = folder;

            foreach (DriverInfo driver in drivers)
            {
                string folderName = SafeName(driver.Published + "_" + Path.GetFileNameWithoutExtension(driver.Original));
                string target = Path.Combine(folder, folderName);
                Directory.CreateDirectory(target);
                if (log != null) log("Esportazione " + driver.Published + " (" + driver.Provider + ")...");
                string arguments = "/export-driver \"" + driver.Published + "\" \"" + target + "\"";
                CommandResult command = DriverService.Run(DriverService.PnputilPath, arguments, 300000, DriverService.ConsoleEncoding);
                string output = (command.StdOut + " " + command.StdErr).Trim();
                if (output.Length > 0 && log != null) log(output);
                if (command.ExitCode == 0)
                {
                    result.Saved++;
                    WriteDriverInfo(target, driver);
                }
                else
                {
                    result.Failed++;
                    result.Errors.Add(driver.Published + ": " + DriverService.FirstLine(output));
                    try
                    {
                        if (Directory.GetFileSystemEntries(target).Length == 0) Directory.Delete(target);
                    }
                    catch { }
                }
            }

            WriteBackupInfo(folder, drivers, result);
            if (createZip)
            {
                try
                {
                    if (log != null) log("Creazione archivio ZIP...");
                    string zipPath = folder + ".zip";
                    ZipFile.CreateFromDirectory(folder, zipPath, CompressionLevel.Optimal, false);
                    result.ZipPath = zipPath;
                    if (log != null) log("Archivio creato: " + zipPath);
                }
                catch (Exception error)
                {
                    if (log != null) log("ZIP non creato: " + error.Message);
                }
            }
            return result;
        }

        private static string SafeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "driver";
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder builder = new StringBuilder();
            foreach (char character in value)
            {
                builder.Append(Array.IndexOf(invalid, character) >= 0 ? '_' : character);
            }
            string name = builder.ToString().Trim().TrimEnd('.');
            if (name.Length > 80) name = name.Substring(0, 80);
            return name.Length == 0 ? "driver" : name;
        }

        private static void WriteDriverInfo(string folder, DriverInfo driver)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Driver: " + driver.Published);
            builder.AppendLine("INF originale: " + driver.Original);
            builder.AppendLine("Produttore: " + driver.Provider);
            builder.AppendLine("Classe: " + driver.ClassName);
            builder.AppendLine("Versione: " + driver.Version);
            builder.AppendLine("Firmatario: " + driver.Signer);
            File.WriteAllText(Path.Combine(folder, "driver_info.txt"), builder.ToString(), new UTF8Encoding(true));
        }

        private static void WriteBackupInfo(string folder, List<DriverInfo> drivers, BackupResult result)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Salva e Installa Driver - Backup");
            builder.AppendLine("Data: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            builder.AppendLine("Computer: " + Environment.MachineName);
            builder.AppendLine("Windows: " + Environment.OSVersion.VersionString);
            builder.AppendLine("Driver richiesti: " + drivers.Count.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("Salvati: " + result.Saved.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("Non riusciti: " + result.Failed.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine();
            foreach (DriverInfo driver in drivers)
            {
                builder.AppendLine(driver.Published + " | " + driver.Original + " | " + driver.Provider + " | " + driver.ClassName + " | " + driver.Version);
            }
            File.WriteAllText(Path.Combine(folder, "backup_info.txt"), builder.ToString(), new UTF8Encoding(true));
            DriverCsv.Write(Path.Combine(folder, "backup_info.csv"), drivers);
        }
    }

    public static class InstallService
    {
        public static InstallResult Install(string folder, Action<string> log)
        {
            if (!Elevation.IsAdmin())
            {
                throw new UnauthorizedAccessException("Per installare i driver servono i privilegi di amministratore.");
            }
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                throw new DirectoryNotFoundException("La cartella selezionata non esiste.");
            }
            string[] infFiles = Directory.GetFiles(folder, "*.inf", SearchOption.AllDirectories);
            if (infFiles.Length == 0)
            {
                throw new InvalidOperationException("Nessun file INF trovato nella cartella.");
            }
            Array.Sort(infFiles, StringComparer.OrdinalIgnoreCase);
            InstallResult result = new InstallResult();
            foreach (string inf in infFiles)
            {
                if (log != null) log("Installazione " + Path.GetFileName(inf) + "...");
                string arguments = "/add-driver \"" + inf + "\" /install";
                CommandResult command = DriverService.Run(DriverService.PnputilPath, arguments, 300000, DriverService.ConsoleEncoding);
                string output = (command.StdOut + " " + command.StdErr).Trim();
                if (output.Length > 0 && log != null) log(output);
                if (command.ExitCode == 0 || command.ExitCode == 3010)
                {
                    result.Installed++;
                    if (command.ExitCode == 3010) result.RebootRequired = true;
                    if (output.IndexOf("reboot", StringComparison.OrdinalIgnoreCase) >= 0 || output.IndexOf("riavvi", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        result.RebootRequired = true;
                    }
                }
                else
                {
                    result.Failed++;
                    result.Errors.Add(Path.GetFileName(inf) + ": " + DriverService.FirstLine(output));
                }
            }
            return result;
        }
    }

    public static class RestorePointService
    {
        public static bool Create(Action<string> log)
        {
            string script = "[Console]::OutputEncoding=[Text.Encoding]::UTF8; Checkpoint-Computer -Description 'Salva e Installa Driver' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop";
            string arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + script + "\"";
            CommandResult result = DriverService.Run("powershell.exe", arguments, 180000, Encoding.UTF8);
            string output = (result.StdOut + " " + result.StdErr).Trim();
            if (output.Length > 0 && log != null) log(output);
            return result.ExitCode == 0;
        }
    }
}
