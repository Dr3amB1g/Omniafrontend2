using OMNIA.Models;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace OMNIA.Services
{
    public class PCOrganizerService
    {
        public List<CleanupItem> ScanForCleanup()
        {
            var items = new List<CleanupItem>();

            // Scan Desktop for shortcuts
            items.AddRange(ScanDesktopShortcuts());

            // Scan Temp files
            items.AddRange(ScanTempFiles());

            // Scan Downloads folder
            items.AddRange(ScanDownloads());

            // Scan Recycle Bin
            items.AddRange(ScanRecycleBin());

            return items;
        }

        private List<CleanupItem> ScanDesktopShortcuts()
        {
            var items = new List<CleanupItem>();
            var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            try
            {
                var shortcuts = Directory.GetFiles(desktopPath, "*.lnk");
                foreach (var shortcut in shortcuts)
                {
                    var fileInfo = new FileInfo(shortcut);
                    items.Add(new CleanupItem
                    {
                        Name = Path.GetFileNameWithoutExtension(shortcut),
                        Category = CleanupCategory.DesktopShortcuts,
                        Path = shortcut,
                        SizeBytes = fileInfo.Length,
                        LastModified = fileInfo.LastWriteTime
                    });
                }
            }
            catch { }

            return items;
        }

        private List<CleanupItem> ScanTempFiles()
        {
            var items = new List<CleanupItem>();
            var tempPath = Path.GetTempPath();

            try
            {
                var tempFiles = Directory.GetFiles(tempPath, "*.*", SearchOption.TopDirectoryOnly);
                foreach (var file in tempFiles.Take(50)) // Limit to 50 for performance
                {
                    try
                    {
                        var fileInfo = new FileInfo(file);
                        // Only show files older than 7 days
                        if ((DateTime.Now - fileInfo.LastWriteTime).TotalDays > 7)
                        {
                            items.Add(new CleanupItem
                            {
                                Name = Path.GetFileName(file),
                                Category = CleanupCategory.TempFiles,
                                Path = file,
                                SizeBytes = fileInfo.Length,
                                LastModified = fileInfo.LastWriteTime
                            });
                        }
                    }
                    catch { }
                }
            }
            catch { }

            return items;
        }

        private List<CleanupItem> ScanDownloads()
        {
            var items = new List<CleanupItem>();
            var downloadsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

            try
            {
                if (Directory.Exists(downloadsPath))
                {
                    var files = Directory.GetFiles(downloadsPath, "*.*", SearchOption.TopDirectoryOnly);
                    foreach (var file in files.Take(30))
                    {
                        try
                        {
                            var fileInfo = new FileInfo(file);
                            // Show files older than 30 days
                            if ((DateTime.Now - fileInfo.LastWriteTime).TotalDays > 30)
                            {
                                items.Add(new CleanupItem
                                {
                                    Name = Path.GetFileName(file),
                                    Category = CleanupCategory.Downloads,
                                    Path = file,
                                    SizeBytes = fileInfo.Length,
                                    LastModified = fileInfo.LastWriteTime
                                });
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }

            return items;
        }

        private List<CleanupItem> ScanRecycleBin()
        {
            var items = new List<CleanupItem>();

            try
            {
                var recycleBinPath = @"C:\$Recycle.Bin";
                if (Directory.Exists(recycleBinPath))
                {
                    var userDirs = Directory.GetDirectories(recycleBinPath);
                    long totalSize = 0;

                    foreach (var userDir in userDirs)
                    {
                        try
                        {
                            var files = Directory.GetFiles(userDir, "*.*", SearchOption.AllDirectories);
                            foreach (var file in files)
                            {
                                try
                                {
                                    var fileInfo = new FileInfo(file);
                                    totalSize += fileInfo.Length;
                                }
                                catch { }
                            }
                        }
                        catch { }
                    }

                    if (totalSize > 0)
                    {
                        items.Add(new CleanupItem
                        {
                            Name = "Recycle Bin",
                            Category = CleanupCategory.RecycleBin,
                            Path = recycleBinPath,
                            SizeBytes = totalSize,
                            LastModified = DateTime.Now
                        });
                    }
                }
            }
            catch { }

            return items;
        }

        public List<StartupProgram> GetStartupPrograms()
        {
            var programs = new List<StartupProgram>();
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Get the enabled/disabled state from StartupApproved keys (what Task Manager uses)
            var approvedRunStates = GetStartupApprovedStates(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run");
            var approvedRun32States = GetStartupApprovedStates(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32");
            var approvedStartupFolderStates = GetStartupApprovedStates(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder");

            // Read from Current User Registry Run key (this is what Task Manager shows)
            ScanRegistryKeyWithApproval(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", programs, seenNames, approvedRunStates, "Registry");

            // Read from Local Machine Registry Run key (system-wide startup programs)
            var approvedRunStatesLM = GetStartupApprovedStates(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run");
            ScanRegistryKeyWithApproval(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", programs, seenNames, approvedRunStatesLM, "Registry");

            // Scan Startup folders
            ScanStartupFolderWithApproval(Environment.GetFolderPath(Environment.SpecialFolder.Startup), programs, seenNames, approvedStartupFolderStates);
            ScanStartupFolderWithApproval(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), programs, seenNames, approvedStartupFolderStates);

            // Calculate impact levels
            CalculateImpactLevels(programs);

            // Mark OMNIA program if it exists
            var omniaProgram = programs.FirstOrDefault(p => p.Name.Equals("OMNIA", StringComparison.OrdinalIgnoreCase));
            if (omniaProgram != null)
            {
                omniaProgram.IsOmnia = true;
                omniaProgram.Publisher = "OMNIA Gaming";
            }

            return programs;
        }

        private Dictionary<string, bool> GetStartupApprovedStates(RegistryKey rootKey, string subKeyPath)
        {
            var states = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var key = rootKey.OpenSubKey(subKeyPath);
                if (key != null)
                {
                    foreach (var valueName in key.GetValueNames())
                    {
                        try
                        {
                            var data = key.GetValue(valueName) as byte[];
                            if (data != null && data.Length >= 1)
                            {
                                // First byte indicates enabled (0x02) or disabled (0x03)
                                bool isEnabled = data[0] == 0x02;

                                // DEBUG
                                System.Diagnostics.Debug.WriteLine($"StartupApproved: {valueName} = {BitConverter.ToString(data)} = {(isEnabled ? "Enabled" : "Disabled")}");

                                states[valueName] = isEnabled;
                            }
                        }
                        catch { }
                    }
                    key.Close();
                }
            }
            catch { }
            return states;
        }

        private void ScanRegistryKeyWithApproval(RegistryKey rootKey, string subKeyPath, List<StartupProgram> programs,
            HashSet<string> seenNames, Dictionary<string, bool> approvedStates, string startupType)
        {
            try
            {
                var key = rootKey.OpenSubKey(subKeyPath);
                if (key != null)
                {
                    foreach (var valueName in key.GetValueNames())
                    {
                        try
                        {
                            // Skip if we've already seen this program name (avoid duplicates)
                            if (seenNames.Contains(valueName))
                                continue;

                            var commandLine = key.GetValue(valueName)?.ToString() ?? "";
                            if (string.IsNullOrWhiteSpace(commandLine))
                                continue;

                            var exePath = ExtractExecutablePath(commandLine);
                            if (string.IsNullOrEmpty(exePath))
                                continue;

                            var fileInfo = File.Exists(exePath) ? new FileInfo(exePath) : null;
                            var publisher = fileInfo != null ? GetFilePublisher(exePath) : "Unknown";

                            // Check if this program is approved (enabled) by Task Manager
                            // Task Manager uses the StartupApproved registry to control enabled/disabled state
                            bool isEnabled = true; // Default to enabled if not found in approval list
                            if (approvedStates.ContainsKey(valueName))
                            {
                                isEnabled = approvedStates[valueName];
                            }

                            var program = new StartupProgram
                            {
                                Name = valueName,
                                Publisher = publisher,
                                Path = exePath,
                                CommandLine = commandLine,
                                StartupType = startupType,
                                FileSizeBytes = fileInfo?.Length ?? 0
                            };
                            program.SetEnabledState(isEnabled); // Set without triggering events
                            programs.Add(program);

                            seenNames.Add(valueName);
                        }
                        catch { }
                    }
                    key.Close();
                }
            }
            catch { }
        }

        private void ScanRegistryKey(RegistryKey rootKey, string subKeyPath, List<StartupProgram> programs, HashSet<string> seenPaths, bool isEnabled)
        {
            try
            {
                var key = rootKey.OpenSubKey(subKeyPath);
                if (key != null)
                {
                    foreach (var valueName in key.GetValueNames())
                    {
                        try
                        {
                            var commandLine = key.GetValue(valueName)?.ToString() ?? "";
                            if (string.IsNullOrWhiteSpace(commandLine))
                                continue;

                            var exePath = ExtractExecutablePath(commandLine);
                            if (string.IsNullOrEmpty(exePath) || seenPaths.Contains(exePath))
                                continue;

                            var fileInfo = File.Exists(exePath) ? new FileInfo(exePath) : null;
                            var publisher = fileInfo != null ? GetFilePublisher(exePath) : "Unknown";

                            programs.Add(new StartupProgram
                            {
                                Name = valueName,
                                Publisher = publisher,
                                Path = exePath,
                                CommandLine = commandLine,
                                IsEnabled = isEnabled,
                                StartupType = "Registry",
                                FileSizeBytes = fileInfo?.Length ?? 0
                            });

                            seenPaths.Add(exePath);
                        }
                        catch { }
                    }
                    key.Close();
                }
            }
            catch { }
        }

        private void ScanStartupFolderWithApproval(string folderPath, List<StartupProgram> programs,
            HashSet<string> seenNames, Dictionary<string, bool> approvedStates)
        {
            try
            {
                if (!Directory.Exists(folderPath))
                    return;

                var files = Directory.GetFiles(folderPath);
                foreach (var file in files)
                {
                    try
                    {
                        var extension = Path.GetExtension(file).ToLowerInvariant();
                        string? targetPath = null;
                        var fileName = Path.GetFileName(file);
                        var programName = Path.GetFileNameWithoutExtension(file);

                        // Skip if we've already seen this program name
                        if (seenNames.Contains(programName))
                            continue;

                        // Handle shortcuts
                        if (extension == ".lnk")
                        {
                            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
                            if (shellType != null)
                            {
                                dynamic? shell = Activator.CreateInstance(shellType);
                                if (shell != null)
                                {
                                    var shortcut = shell.CreateShortcut(file);
                                    targetPath = shortcut.TargetPath;
                                }
                            }
                        }
                        else if (extension == ".exe")
                        {
                            targetPath = file;
                        }

                        if (string.IsNullOrEmpty(targetPath))
                            continue;

                        var fileInfo = File.Exists(targetPath) ? new FileInfo(targetPath) : null;
                        var publisher = fileInfo != null ? GetFilePublisher(targetPath) : "Unknown";

                        // Check approved state using the file name (Task Manager uses the .lnk filename)
                        bool isEnabled = true;
                        if (approvedStates.ContainsKey(fileName))
                        {
                            isEnabled = approvedStates[fileName];
                        }

                        var program = new StartupProgram
                        {
                            Name = programName,
                            Publisher = publisher,
                            Path = targetPath,
                            StartupType = "Startup Folder",
                            FileSizeBytes = fileInfo?.Length ?? 0
                        };
                        program.SetEnabledState(isEnabled);
                        programs.Add(program);

                        seenNames.Add(programName);
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void ScanStartupFolder(string folderPath, List<StartupProgram> programs, HashSet<string> seenPaths)
        {
            try
            {
                if (!Directory.Exists(folderPath))
                    return;

                var files = Directory.GetFiles(folderPath);
                foreach (var file in files)
                {
                    try
                    {
                        var extension = Path.GetExtension(file).ToLowerInvariant();
                        string? targetPath = null;

                        // Handle shortcuts
                        if (extension == ".lnk")
                        {
                            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
                            if (shellType != null)
                            {
                                dynamic? shell = Activator.CreateInstance(shellType);
                                if (shell != null)
                                {
                                    var shortcut = shell.CreateShortcut(file);
                                    targetPath = shortcut.TargetPath;
                                }
                            }
                        }
                        else if (extension == ".exe")
                        {
                            targetPath = file;
                        }

                        if (string.IsNullOrEmpty(targetPath) || seenPaths.Contains(targetPath))
                            continue;

                        var fileInfo = File.Exists(targetPath) ? new FileInfo(targetPath) : null;
                        var publisher = fileInfo != null ? GetFilePublisher(targetPath) : "Unknown";

                        programs.Add(new StartupProgram
                        {
                            Name = Path.GetFileNameWithoutExtension(file),
                            Publisher = publisher,
                            Path = targetPath,
                            IsEnabled = true,
                            StartupType = "Startup Folder",
                            FileSizeBytes = fileInfo?.Length ?? 0
                        });

                        seenPaths.Add(targetPath);
                    }
                    catch { }
                }
            }
            catch { }
        }

        private string ExtractExecutablePath(string commandLine)
        {
            try
            {
                commandLine = commandLine.Trim();

                // Remove quotes
                if (commandLine.StartsWith("\""))
                {
                    var endQuote = commandLine.IndexOf("\"", 1);
                    if (endQuote > 0)
                    {
                        return commandLine.Substring(1, endQuote - 1);
                    }
                }

                // Split by space and take first part
                var parts = commandLine.Split(' ');
                return parts[0];
            }
            catch
            {
                return commandLine;
            }
        }

        private string GetFilePublisher(string filePath)
        {
            try
            {
                var versionInfo = System.Diagnostics.FileVersionInfo.GetVersionInfo(filePath);
                return !string.IsNullOrEmpty(versionInfo.CompanyName) ? versionInfo.CompanyName : "Unknown publisher";
            }
            catch
            {
                return "Unknown publisher";
            }
        }

        private void CalculateImpactLevels(List<StartupProgram> programs)
        {
            // Known high-impact programs
            var highImpactPrograms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "steam", "epicgameslauncher", "origin", "uplay", "discord", "spotify",
                "chrome", "firefox", "edge", "teams", "zoom", "skype", "slack"
            };

            // Known low-impact programs
            var lowImpactPrograms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "omnia", "notepad", "calculator", "snipping", "onenote"
            };

            foreach (var program in programs)
            {
                if (program.IsOmnia)
                {
                    program.ImpactLevel = "Low";
                    continue;
                }

                var fileName = Path.GetFileNameWithoutExtension(program.Path).ToLowerInvariant();

                // Check known programs first
                if (highImpactPrograms.Any(h => fileName.Contains(h)))
                {
                    program.ImpactLevel = "High";
                }
                else if (lowImpactPrograms.Any(l => fileName.Contains(l)))
                {
                    program.ImpactLevel = "Low";
                }
                // Calculate based on file size
                else if (program.FileSizeBytes > 50_000_000) // > 50 MB
                {
                    program.ImpactLevel = "High";
                }
                else if (program.FileSizeBytes > 10_000_000) // > 10 MB
                {
                    program.ImpactLevel = "Medium";
                }
                else
                {
                    program.ImpactLevel = "Low";
                }
            }
        }

        public bool ToggleStartupProgram(StartupProgram program)
        {
            try
            {
                if (program.StartupType == "Registry")
                {
                    return ToggleRegistryStartupApproved(program);
                }
                else if (program.StartupType == "Startup Folder")
                {
                    return ToggleStartupFolderApproved(program);
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private bool ToggleRegistryStartupApproved(StartupProgram program)
        {
            try
            {
                // This is the method Task Manager uses!
                // It modifies the StartupApproved registry key, not the Run key itself

                // First check if this is a HKCU or HKLM program
                bool isCurrentUser = false;
                var checkKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
                if (checkKey != null)
                {
                    isCurrentUser = checkKey.GetValue(program.Name) != null;
                    checkKey.Close();
                }

                // Use the appropriate StartupApproved registry location
                RegistryKey? approvedKey = null;
                if (isCurrentUser)
                {
                    approvedKey = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", true);
                }
                else
                {
                    // Try HKLM (this may require admin privileges)
                    try
                    {
                        approvedKey = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", true);
                    }
                    catch
                    {
                        // Fall back to HKCU if HKLM access denied
                        approvedKey = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", true);
                    }
                }

                if (approvedKey != null)
                {
                    // Create the binary data that Task Manager uses
                    // First byte: 0x02 = enabled, 0x03 = disabled
                    // Followed by timestamp data (12 bytes total)
                    byte[] data = new byte[12];

                    if (!program.IsEnabled)
                    {
                        // Currently disabled, enable it
                        data[0] = 0x02; // Enable
                        program.IsEnabled = true;
                    }
                    else
                    {
                        // Currently enabled, disable it
                        data[0] = 0x03; // Disable
                        program.IsEnabled = false;
                    }

                    // Set timestamp (current time as FILETIME)
                    long fileTime = DateTime.UtcNow.ToFileTimeUtc();
                    byte[] timeBytes = BitConverter.GetBytes(fileTime);
                    Array.Copy(timeBytes, 0, data, 4, 8);

                    approvedKey.SetValue(program.Name, data, Microsoft.Win32.RegistryValueKind.Binary);
                    approvedKey.Close();
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private bool ToggleStartupFolderApproved(StartupProgram program)
        {
            try
            {
                // For startup folder items, Task Manager uses StartupApproved\StartupFolder
                var approvedKey = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder", true);
                if (approvedKey != null)
                {
                    // Need to find the actual .lnk filename
                    var startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                    var commonStartupFolder = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);

                    string? shortcutFileName = null;
                    if (Directory.Exists(startupFolder))
                    {
                        var files = Directory.GetFiles(startupFolder, program.Name + ".lnk");
                        if (files.Length > 0)
                        {
                            shortcutFileName = Path.GetFileName(files[0]);
                        }
                    }

                    if (shortcutFileName == null && Directory.Exists(commonStartupFolder))
                    {
                        var files = Directory.GetFiles(commonStartupFolder, program.Name + ".lnk");
                        if (files.Length > 0)
                        {
                            shortcutFileName = Path.GetFileName(files[0]);
                        }
                    }

                    if (shortcutFileName != null)
                    {
                        byte[] data = new byte[12];

                        if (!program.IsEnabled)
                        {
                            data[0] = 0x02; // Enable
                            program.IsEnabled = true;
                        }
                        else
                        {
                            data[0] = 0x03; // Disable
                            program.IsEnabled = false;
                        }

                        long fileTime = DateTime.UtcNow.ToFileTimeUtc();
                        byte[] timeBytes = BitConverter.GetBytes(fileTime);
                        Array.Copy(timeBytes, 0, data, 4, 8);

                        approvedKey.SetValue(shortcutFileName, data, Microsoft.Win32.RegistryValueKind.Binary);
                        approvedKey.Close();
                        return true;
                    }

                    approvedKey.Close();
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private bool ToggleRegistryStartup(StartupProgram program)
        {
            try
            {
                // Try Current User first
                var currentUserKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                if (currentUserKey != null)
                {
                    var valueNames = currentUserKey.GetValueNames();
                    if (valueNames.Contains(program.Name))
                    {
                        if (program.IsEnabled)
                        {
                            // Disable: Remove from Run, add to backup location
                            var value = currentUserKey.GetValue(program.Name);
                            currentUserKey.DeleteValue(program.Name);

                            var backupKey = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\OMNIA\DisabledStartup");
                            if (value != null) backupKey?.SetValue(program.Name, value);
                            backupKey?.Close();

                            program.IsEnabled = false;
                        }
                        else
                        {
                            // Enable: Restore from backup
                            var backupKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\OMNIA\DisabledStartup");
                            var value = backupKey?.GetValue(program.Name);
                            if (value != null)
                            {
                                currentUserKey.SetValue(program.Name, value);
                                var deleteKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\OMNIA\DisabledStartup", true);
                                deleteKey?.DeleteValue(program.Name);
                                deleteKey?.Close();
                                program.IsEnabled = true;
                            }
                            backupKey?.Close();
                        }

                        currentUserKey.Close();
                        return true;
                    }
                    currentUserKey.Close();
                }

                // Try Local Machine
                var localMachineKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                if (localMachineKey != null)
                {
                    var valueNames = localMachineKey.GetValueNames();
                    if (valueNames.Contains(program.Name))
                    {
                        if (program.IsEnabled)
                        {
                            var value = localMachineKey.GetValue(program.Name);
                            localMachineKey.DeleteValue(program.Name);

                            var backupKey = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\OMNIA\DisabledStartup");
                            if (value != null) backupKey?.SetValue(program.Name, value);
                            backupKey?.Close();

                            program.IsEnabled = false;
                        }
                        else
                        {
                            var backupKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\OMNIA\DisabledStartup");
                            var value = backupKey?.GetValue(program.Name);
                            if (value != null)
                            {
                                localMachineKey.SetValue(program.Name, value);
                                var deleteKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\OMNIA\DisabledStartup", true);
                                deleteKey?.DeleteValue(program.Name);
                                deleteKey?.Close();
                                program.IsEnabled = true;
                            }
                            backupKey?.Close();
                        }

                        localMachineKey.Close();
                        return true;
                    }
                    localMachineKey.Close();
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private bool ToggleStartupFolderItem(StartupProgram program)
        {
            try
            {
                var startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                var commonStartupFolder = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);

                var fileName = program.Name + ".lnk";
                var userPath = Path.Combine(startupFolder, fileName);
                var commonPath = Path.Combine(commonStartupFolder, fileName);

                if (File.Exists(userPath))
                {
                    if (program.IsEnabled)
                    {
                        // Disable: Rename with .disabled extension
                        File.Move(userPath, userPath + ".disabled");
                        program.IsEnabled = false;
                    }
                    else
                    {
                        // Enable: Remove .disabled extension
                        if (File.Exists(userPath + ".disabled"))
                        {
                            File.Move(userPath + ".disabled", userPath);
                            program.IsEnabled = true;
                        }
                    }
                    return true;
                }
                else if (File.Exists(commonPath))
                {
                    if (program.IsEnabled)
                    {
                        File.Move(commonPath, commonPath + ".disabled");
                        program.IsEnabled = false;
                    }
                    else
                    {
                        if (File.Exists(commonPath + ".disabled"))
                        {
                            File.Move(commonPath + ".disabled", commonPath);
                            program.IsEnabled = true;
                        }
                    }
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        public bool AddStartupProgram(string programName, string executablePath)
        {
            try
            {
                // Add to Current User registry (doesn't require admin privileges)
                var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                if (key != null)
                {
                    // Check if program already exists
                    if (key.GetValue(programName) != null)
                    {
                        key.Close();
                        return false; // Already exists
                    }

                    // Add the program with quotes to handle paths with spaces
                    key.SetValue(programName, $"\"{executablePath}\"");
                    key.Close();
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        public bool RemoveStartupProgram(StartupProgram program)
        {
            try
            {
                if (program.StartupType == "Registry")
                {
                    // Try Current User first
                    var currentUserKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                    if (currentUserKey != null)
                    {
                        var valueNames = currentUserKey.GetValueNames();
                        if (valueNames.Contains(program.Name))
                        {
                            currentUserKey.DeleteValue(program.Name);
                            currentUserKey.Close();

                            // Also remove from backup if it exists
                            var backupKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\OMNIA\DisabledStartup", true);
                            if (backupKey != null)
                            {
                                if (backupKey.GetValueNames().Contains(program.Name))
                                {
                                    backupKey.DeleteValue(program.Name);
                                }
                                backupKey.Close();
                            }

                            return true;
                        }
                        currentUserKey.Close();
                    }

                    // Try Local Machine
                    var localMachineKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                    if (localMachineKey != null)
                    {
                        var valueNames = localMachineKey.GetValueNames();
                        if (valueNames.Contains(program.Name))
                        {
                            localMachineKey.DeleteValue(program.Name);
                            localMachineKey.Close();

                            // Also remove from backup if it exists
                            var backupKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\OMNIA\DisabledStartup", true);
                            if (backupKey != null)
                            {
                                if (backupKey.GetValueNames().Contains(program.Name))
                                {
                                    backupKey.DeleteValue(program.Name);
                                }
                                backupKey.Close();
                            }

                            return true;
                        }
                        localMachineKey.Close();
                    }

                    return false;
                }
                else if (program.StartupType == "Startup Folder")
                {
                    var startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                    var commonStartupFolder = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);

                    var fileName = program.Name + ".lnk";
                    var userPath = Path.Combine(startupFolder, fileName);
                    var commonPath = Path.Combine(commonStartupFolder, fileName);

                    // Delete the shortcut file
                    if (File.Exists(userPath))
                    {
                        File.Delete(userPath);
                        return true;
                    }
                    else if (File.Exists(commonPath))
                    {
                        File.Delete(commonPath);
                        return true;
                    }

                    // Also check for disabled files
                    if (File.Exists(userPath + ".disabled"))
                    {
                        File.Delete(userPath + ".disabled");
                        return true;
                    }
                    else if (File.Exists(commonPath + ".disabled"))
                    {
                        File.Delete(commonPath + ".disabled");
                        return true;
                    }

                    return false;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        public List<PCStorageInfo> GetStorageInfo()
        {
            var drives = new List<PCStorageInfo>();

            try
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    if (drive.IsReady && drive.DriveType == DriveType.Fixed)
                    {
                        drives.Add(new PCStorageInfo
                        {
                            DriveLetter = drive.Name,
                            Label = drive.VolumeLabel,
                            TotalSpace = drive.TotalSize,
                            FreeSpace = drive.AvailableFreeSpace
                        });
                    }
                }
            }
            catch { }

            return drives;
        }

        public bool DeleteCleanupItems(List<CleanupItem> items)
        {
            bool allSuccess = true;

            foreach (var item in items)
            {
                try
                {
                    if (item.Category == CleanupCategory.RecycleBin)
                    {
                        // Empty recycle bin using Shell
                        // For now, just mark as success
                        continue;
                    }

                    if (File.Exists(item.Path))
                    {
                        File.Delete(item.Path);
                    }
                    else if (Directory.Exists(item.Path))
                    {
                        Directory.Delete(item.Path, true);
                    }
                }
                catch
                {
                    allSuccess = false;
                }
            }

            return allSuccess;
        }

        public List<StorageCategory> AnalyzeDriveStorage(PCStorageInfo driveInfo, Action<double, string>? progressCallback = null)
        {
            var categories = new Dictionary<string, long>
            {
                { "Documents", 0 },
                { "Images", 0 },
                { "Videos", 0 },
                { "Music", 0 },
                { "Games", 0 },
                { "Applications", 0 },
                { "System", 0 },
                { "Other", 0 }
            };

            // Define file extensions for each category
            var documentExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".pdf", ".doc", ".docx", ".txt", ".xls", ".xlsx", ".ppt", ".pptx",
                ".odt", ".rtf", ".csv", ".xml", ".json", ".log", ".md"
            };

            var imageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".ico",
                ".webp", ".tiff", ".tif", ".psd", ".ai", ".raw", ".cr2", ".nef"
            };

            var videoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm",
                ".m4v", ".mpg", ".mpeg", ".3gp", ".f4v", ".vob"
            };

            var musicExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".mp3", ".wav", ".flac", ".aac", ".ogg", ".wma", ".m4a",
                ".ape", ".alac", ".opus", ".mid", ".midi"
            };

            var appExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".exe", ".msi", ".dll", ".sys", ".bat", ".cmd", ".ps1"
            };

            try
            {
                // Ensure drive path ends with backslash for proper directory operations
                var drivePath = driveInfo.DriveLetter;
                if (!drivePath.EndsWith("\\"))
                {
                    drivePath += "\\";
                }

                progressCallback?.Invoke(0, "Initializing scan...");

                // Track progress
                int directoriesScanned = 0;
                int filesScanned = 0;
                var lastProgressUpdate = DateTime.Now;

                // Scan the entire drive and categorize all files by extension
                ScanDirectoryByExtension(drivePath, categories, documentExtensions, imageExtensions,
                    videoExtensions, musicExtensions, appExtensions, ref directoriesScanned, ref filesScanned,
                    lastProgressUpdate, progressCallback);

                // Calculate total size from all categories
                long totalCategorized = categories.Values.Sum();

                // Convert to StorageCategory objects
                var storageCategoryList = new List<StorageCategory>();
                var colorPalette = new Dictionary<string, string>
                {
                    { "Documents", "#4A90E2" },
                    { "Images", "#E91E63" },
                    { "Videos", "#9C27B0" },
                    { "Music", "#00BCD4" },
                    { "Games", "#4CAF50" },
                    { "Applications", "#FF9800" },
                    { "System", "#F44336" },
                    { "Other", "#9E9E9E" }
                };

                var iconMap = new Dictionary<string, string>
                {
                    { "Documents", "📄" },
                    { "Images", "🖼️" },
                    { "Videos", "🎬" },
                    { "Music", "🎵" },
                    { "Games", "🎮" },
                    { "Applications", "⚙️" },
                    { "System", "💻" },
                    { "Other", "📦" }
                };

                foreach (var category in categories.OrderByDescending(c => c.Value))
                {
                    if (category.Value > 0)
                    {
                        storageCategoryList.Add(new StorageCategory
                        {
                            Name = category.Key,
                            Icon = iconMap[category.Key],
                            SizeBytes = category.Value,
                            Percentage = totalCategorized > 0 ? (double)category.Value / totalCategorized * 100 : 0,
                            Color = colorPalette[category.Key]
                        });
                    }
                }

                return storageCategoryList;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error analyzing drive storage: {ex.Message}");
                return new List<StorageCategory>();
            }
        }

        private void ScanDirectoryByExtension(
            string path,
            Dictionary<string, long> categories,
            HashSet<string> documentExtensions,
            HashSet<string> imageExtensions,
            HashSet<string> videoExtensions,
            HashSet<string> musicExtensions,
            HashSet<string> appExtensions,
            ref int directoriesScanned,
            ref int filesScanned,
            DateTime lastProgressUpdate,
            Action<double, string>? progressCallback = null)
        {
            try
            {
                directoriesScanned++;

                // Report progress every 100 directories
                if (directoriesScanned % 100 == 0 && progressCallback != null)
                {
                    progressCallback(0, $"Scanned {directoriesScanned:N0} directories, {filesScanned:N0} files...");
                }

                var pathLower = path.ToLowerInvariant();

                // Identify special folders
                bool isWindowsFolder = pathLower.Contains("\\windows\\") || pathLower.EndsWith("\\windows");
                bool isSystemFolder = pathLower.Contains("\\system32") || pathLower.Contains("\\syswow64");
                bool isProgramFiles = pathLower.Contains("\\program files\\") || pathLower.Contains("\\program files (x86)\\");
                bool isSteamFolder = pathLower.Contains("\\steam\\") || pathLower.Contains("\\steamapps\\");
                bool isEpicGamesFolder = pathLower.Contains("\\epic games\\");
                bool isGamesFolder = isSteamFolder || isEpicGamesFolder;

                // Get all files in current directory
                string[] files;
                try
                {
                    files = Directory.GetFiles(path);
                }
                catch
                {
                    return; // Skip directories we can't access
                }

                foreach (var file in files)
                {
                    filesScanned++;

                    try
                    {
                        var fileInfo = new FileInfo(file);
                        var extension = fileInfo.Extension.ToLowerInvariant();
                        long size = fileInfo.Length;

                        // Categorize based on location first, then by extension
                        bool categorized = false;

                        if (isWindowsFolder || isSystemFolder)
                        {
                            categories["System"] += size;
                            categorized = true;
                        }
                        else if (isGamesFolder)
                        {
                            categories["Games"] += size;
                            categorized = true;
                        }
                        else if (isProgramFiles)
                        {
                            categories["Applications"] += size;
                            categorized = true;
                        }
                        else if (documentExtensions.Contains(extension))
                        {
                            categories["Documents"] += size;
                            categorized = true;
                        }
                        else if (imageExtensions.Contains(extension))
                        {
                            categories["Images"] += size;
                            categorized = true;
                        }
                        else if (videoExtensions.Contains(extension))
                        {
                            categories["Videos"] += size;
                            categorized = true;
                        }
                        else if (musicExtensions.Contains(extension))
                        {
                            categories["Music"] += size;
                            categorized = true;
                        }

                        // Add to "Other" if not categorized
                        if (!categorized)
                        {
                            categories["Other"] += size;
                        }
                    }
                    catch { }
                }

                // Recursively scan subdirectories
                string[] subDirs;
                try
                {
                    subDirs = Directory.GetDirectories(path);
                }
                catch
                {
                    return; // Skip directories we can't access
                }

                foreach (var dir in subDirs)
                {
                    ScanDirectoryByExtension(dir, categories, documentExtensions,
                        imageExtensions, videoExtensions, musicExtensions, appExtensions,
                        ref directoriesScanned, ref filesScanned, lastProgressUpdate, progressCallback);
                }
            }
            catch { }
        }

        private long GetFolderSize(string folderPath, int maxDepth = 10, int currentDepth = 0)
        {
            long size = 0;

            try
            {
                if (!Directory.Exists(folderPath) || currentDepth >= maxDepth)
                    return 0;

                // Get all files in current directory
                var files = Directory.GetFiles(folderPath);
                foreach (var file in files)
                {
                    try
                    {
                        var fileInfo = new FileInfo(file);
                        size += fileInfo.Length;
                    }
                    catch { }
                }

                // Recursively get subdirectories
                if (currentDepth < maxDepth)
                {
                    var subDirs = Directory.GetDirectories(folderPath);
                    foreach (var dir in subDirs)
                    {
                        size += GetFolderSize(dir, maxDepth, currentDepth + 1);
                    }
                }
            }
            catch { }

            return size;
        }

        // Desktop Scanner Methods
        public List<DesktopItem> ScanDesktopItems()
        {
            var items = new List<DesktopItem>();
            var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            try
            {
                // Scan all files
                var files = Directory.GetFiles(desktopPath);
                foreach (var file in files)
                {
                    try
                    {
                        var item = CreateDesktopItemFromFile(file);
                        if (item != null)
                        {
                            items.Add(item);
                        }
                    }
                    catch { }
                }

                // Scan all directories
                var directories = Directory.GetDirectories(desktopPath);
                foreach (var dir in directories)
                {
                    try
                    {
                        var item = CreateDesktopItemFromDirectory(dir);
                        if (item != null)
                        {
                            items.Add(item);
                        }
                    }
                    catch { }
                }

                // Detect duplicates
                DetectDuplicates(items);
            }
            catch { }

            return items;
        }

        private DesktopItem? CreateDesktopItemFromFile(string filePath)
        {
            try
            {
                var fileInfo = new FileInfo(filePath);
                var extension = fileInfo.Extension.ToLowerInvariant();

                var item = new DesktopItem
                {
                    Name = Path.GetFileNameWithoutExtension(filePath),
                    Path = filePath,
                    SizeBytes = fileInfo.Length,
                    LastModified = fileInfo.LastWriteTime,
                    IsFolder = false,
                    IsShortcut = extension == ".lnk" || extension == ".url"
                };

                // Determine type
                item.Type = DetermineItemType(extension, filePath);

                // Get shortcut target if applicable
                if (item.IsShortcut)
                {
                    item.TargetPath = GetShortcutTarget(filePath);
                }

                return item;
            }
            catch
            {
                return null;
            }
        }

        private DesktopItem? CreateDesktopItemFromDirectory(string dirPath)
        {
            try
            {
                var dirInfo = new DirectoryInfo(dirPath);
                var size = GetFolderSize(dirPath, maxDepth: 3); // Limit depth for performance

                return new DesktopItem
                {
                    Name = dirInfo.Name,
                    Path = dirPath,
                    SizeBytes = size,
                    LastModified = dirInfo.LastWriteTime,
                    IsFolder = true,
                    IsShortcut = false,
                    Type = DesktopItemType.Folder
                };
            }
            catch
            {
                return null;
            }
        }

        private DesktopItemType DetermineItemType(string extension, string filePath)
        {
            var fileName = Path.GetFileName(filePath).ToLowerInvariant();

            // System items
            if (fileName.Contains("recycle") || fileName.Contains("this pc") || fileName.Contains("my computer"))
            {
                return DesktopItemType.System;
            }

            // Browser shortcuts
            var browsers = new[] { "chrome", "firefox", "edge", "opera", "brave", "safari" };
            if (browsers.Any(b => fileName.Contains(b)))
            {
                return DesktopItemType.Browser;
            }

            // By extension
            if (extension == ".lnk" || extension == ".url")
            {
                return DesktopItemType.Shortcut;
            }

            if (extension == ".exe" || extension == ".msi")
            {
                return DesktopItemType.Executable;
            }

            var imageExts = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".ico", ".webp" };
            if (imageExts.Contains(extension))
            {
                return DesktopItemType.Image;
            }

            var videoExts = new[] { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm" };
            if (videoExts.Contains(extension))
            {
                return DesktopItemType.Video;
            }

            var audioExts = new[] { ".mp3", ".wav", ".flac", ".aac", ".ogg", ".wma", ".m4a" };
            if (audioExts.Contains(extension))
            {
                return DesktopItemType.Audio;
            }

            var docExts = new[] { ".pdf", ".doc", ".docx", ".txt", ".xls", ".xlsx", ".ppt", ".pptx" };
            if (docExts.Contains(extension))
            {
                return DesktopItemType.Document;
            }

            var archiveExts = new[] { ".zip", ".rar", ".7z", ".tar", ".gz" };
            if (archiveExts.Contains(extension))
            {
                return DesktopItemType.Archive;
            }

            return DesktopItemType.Unknown;
        }

        private string? GetShortcutTarget(string shortcutPath)
        {
            try
            {
                if (Path.GetExtension(shortcutPath).ToLowerInvariant() == ".lnk")
                {
                    Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
                    if (shellType != null)
                    {
                        dynamic? shell = Activator.CreateInstance(shellType);
                        if (shell != null)
                        {
                            var shortcut = shell.CreateShortcut(shortcutPath);
                            string targetPath = shortcut.TargetPath;
                            return targetPath;
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        private void DetectDuplicates(List<DesktopItem> items)
        {
            var hashGroups = new Dictionary<string, List<DesktopItem>>();

            // Group by hash for files only (not folders or shortcuts)
            foreach (var item in items.Where(i => !i.IsFolder && !i.IsShortcut && i.SizeBytes > 0))
            {
                try
                {
                    var hash = CalculateFileHash(item.Path);
                    if (hash != null)
                    {
                        if (!hashGroups.ContainsKey(hash))
                        {
                            hashGroups[hash] = new List<DesktopItem>();
                        }
                        hashGroups[hash].Add(item);
                        item.DuplicateHash = hash;
                    }
                }
                catch { }
            }

            // Mark duplicates
            foreach (var group in hashGroups.Values.Where(g => g.Count > 1))
            {
                foreach (var item in group)
                {
                    item.IsDuplicate = true;
                }
            }
        }

        private string? CalculateFileHash(string filePath)
        {
            try
            {
                using (var md5 = MD5.Create())
                using (var stream = System.IO.File.OpenRead(filePath))
                {
                    var hash = md5.ComputeHash(stream);
                    return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
                }
            }
            catch
            {
                return null;
            }
        }

        public bool DeleteToRecycleBin(string path)
        {
            try
            {
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,
                    Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                    Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool DeleteDirectoryToRecycleBin(string path)
        {
            try
            {
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path,
                    Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                    Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public List<string> GetFolderContents(string folderPath, int maxDepth = 2)
        {
            var contents = new List<string>();

            try
            {
                if (!Directory.Exists(folderPath))
                    return contents;

                // Get immediate files and folders
                var files = Directory.GetFiles(folderPath);
                var dirs = Directory.GetDirectories(folderPath);

                foreach (var file in files)
                {
                    contents.Add($"📄 {Path.GetFileName(file)}");
                }

                foreach (var dir in dirs)
                {
                    contents.Add($"📁 {Path.GetFileName(dir)}/");
                }

                // Add count summary
                contents.Insert(0, $"Contains: {files.Length} files, {dirs.Length} folders");
            }
            catch { }

            return contents;
        }

        public DeepAnalysisResult DeepAnalyzeDriveStorage(PCStorageInfo driveInfo, Action<double, string, string>? progressCallback = null)
        {
            var startTime = DateTime.Now;
            var result = new DeepAnalysisResult();

            // File categorization tracking
            var categoryStats = new Dictionary<string, CategoryStats>
            {
                { "Documents", new CategoryStats { Name = "Documents", Icon = "📄", Color = "#4A90E2" } },
                { "Images", new CategoryStats { Name = "Images", Icon = "🖼️", Color = "#E91E63" } },
                { "Videos", new CategoryStats { Name = "Videos", Icon = "🎬", Color = "#9C27B0" } },
                { "Music", new CategoryStats { Name = "Music", Icon = "🎵", Color = "#00BCD4" } },
                { "Games", new CategoryStats { Name = "Games", Icon = "🎮", Color = "#4CAF50" } },
                { "Applications", new CategoryStats { Name = "Applications", Icon = "⚙️", Color = "#FF9800" } },
                { "System", new CategoryStats { Name = "System", Icon = "💻", Color = "#F44336" } },
                { "Other", new CategoryStats { Name = "Other", Icon = "📦", Color = "#9E9E9E" } }
            };

            // Collections for special findings
            var largeFiles = new List<LargeFileInfo>();
            var oldFiles = new List<OldFileInfo>();
            var fileHashes = new Dictionary<string, List<DuplicateFileInfo>>();
            var folderSizes = new Dictionary<string, FolderStats>();

            // Extension definitions
            var documentExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".pdf", ".doc", ".docx", ".txt", ".xls", ".xlsx", ".ppt", ".pptx",
                ".odt", ".rtf", ".csv", ".xml", ".json", ".log", ".md"
            };

            var imageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".ico",
                ".webp", ".tiff", ".tif", ".psd", ".ai", ".raw", ".cr2", ".nef"
            };

            var videoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm",
                ".m4v", ".mpg", ".mpeg", ".3gp", ".f4v", ".vob"
            };

            var musicExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".mp3", ".wav", ".flac", ".aac", ".ogg", ".wma", ".m4a",
                ".ape", ".alac", ".opus", ".mid", ".midi"
            };

            var appExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".exe", ".msi", ".dll", ".sys", ".bat", ".cmd", ".ps1"
            };

            try
            {
                var drivePath = driveInfo.DriveLetter;
                if (!drivePath.EndsWith("\\"))
                    drivePath += "\\";

                progressCallback?.Invoke(0, "Starting comprehensive drive scan...", "Estimating time...");

                long totalFiles = 0;
                long totalDirs = 0;

                // Perform the deep scan
                DeepScanDirectory(drivePath, categoryStats, documentExtensions, imageExtensions,
                    videoExtensions, musicExtensions, appExtensions, largeFiles, oldFiles,
                    fileHashes, folderSizes, ref totalFiles, ref totalDirs, progressCallback, startTime);

                result.TotalFilesScanned = totalFiles;
                result.TotalDirectoriesScanned = totalDirs;

                // Process category statistics
                progressCallback?.Invoke(90, "Processing analysis results...", "Almost done...");

                long totalCategorizedSize = categoryStats.Values.Sum(c => c.TotalSize);
                foreach (var category in categoryStats.Values.OrderByDescending(c => c.TotalSize))
                {
                    if (category.FileCount > 0)
                    {
                        result.CategoryDetails.Add(new CategoryDetail
                        {
                            Name = category.Name,
                            Icon = category.Icon,
                            Color = category.Color,
                            FileCount = category.FileCount,
                            TotalSizeBytes = category.TotalSize,
                            Percentage = totalCategorizedSize > 0 ? (double)category.TotalSize / totalCategorizedSize * 100 : 0,
                            TopExtensions = category.Extensions.OrderByDescending(e => e.Value).Take(5).Select(e => $"{e.Key} ({e.Value:N0})").ToList(),
                            TopLocations = category.Locations.OrderByDescending(l => l.Value).Take(5).Select(l => $"{l.Key} ({FormatBytes(l.Value)})").ToList()
                        });
                    }
                }

                // Process large files (sort by size, take top 50)
                result.LargeFiles = largeFiles.OrderByDescending(f => f.SizeBytes).Take(50).ToList();
                result.TotalLargeFilesSize = largeFiles.Sum(f => f.SizeBytes);

                // Process old files (sort by age, take top 100)
                result.OldFiles = oldFiles.OrderByDescending(f => f.DaysSinceAccessed).Take(100).ToList();
                result.TotalOldFilesSize = oldFiles.Sum(f => f.SizeBytes);

                // Process duplicates
                foreach (var hashGroup in fileHashes.Where(g => g.Value.Count > 1))
                {
                    var firstFile = hashGroup.Value.First();
                    var fileSize = new FileInfo(firstFile.Path).Length;

                    result.DuplicateGroups.Add(new DuplicateGroup
                    {
                        Hash = hashGroup.Key,
                        Files = hashGroup.Value,
                        FileSize = fileSize
                    });
                }
                result.TotalDuplicatesSize = result.DuplicateGroups.Sum(g => g.TotalWastedSpace);

                // Process largest folders (top 20)
                result.LargestFolders = folderSizes.Values
                    .OrderByDescending(f => f.Size)
                    .Take(20)
                    .Select(f => new FolderSizeInfo
                    {
                        Path = f.Path,
                        Name = Path.GetFileName(f.Path) ?? f.Path,
                        SizeBytes = f.Size,
                        FileCount = f.FileCount
                    })
                    .ToList();

                result.ScanCompletedAt = DateTime.Now;
                result.ScanDuration = result.ScanCompletedAt - startTime;

                progressCallback?.Invoke(100, "Deep analysis complete!", "Done!");

                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in deep analysis: {ex.Message}");
                result.ScanCompletedAt = DateTime.Now;
                result.ScanDuration = result.ScanCompletedAt - startTime;
                return result;
            }
        }

        private void DeepScanDirectory(
            string path,
            Dictionary<string, CategoryStats> categoryStats,
            HashSet<string> documentExtensions,
            HashSet<string> imageExtensions,
            HashSet<string> videoExtensions,
            HashSet<string> musicExtensions,
            HashSet<string> appExtensions,
            List<LargeFileInfo> largeFiles,
            List<OldFileInfo> oldFiles,
            Dictionary<string, List<DuplicateFileInfo>> fileHashes,
            Dictionary<string, FolderStats> folderSizes,
            ref long totalFiles,
            ref long totalDirs,
            Action<double, string, string>? progressCallback,
            DateTime startTime)
        {
            try
            {
                totalDirs++;

                // Progress update every 50 directories
                if (totalDirs % 50 == 0 && progressCallback != null)
                {
                    double progress = Math.Min(85, totalDirs / 100.0); // Cap at 85% for scanning phase

                    // Calculate estimated time remaining
                    var elapsed = DateTime.Now - startTime;
                    string estimatedTime = "";
                    if (progress > 5) // Only estimate after 5% to get better accuracy
                    {
                        var totalEstimatedTime = TimeSpan.FromSeconds(elapsed.TotalSeconds / (progress / 100.0));
                        var remaining = totalEstimatedTime - elapsed;

                        if (remaining.TotalHours >= 1)
                            estimatedTime = $"~{remaining.Hours}h {remaining.Minutes}m remaining";
                        else if (remaining.TotalMinutes >= 1)
                            estimatedTime = $"~{remaining.Minutes}m {remaining.Seconds}s remaining";
                        else
                            estimatedTime = $"~{remaining.Seconds}s remaining";
                    }

                    progressCallback(progress, $"Scanned {totalDirs:N0} directories, {totalFiles:N0} files...", estimatedTime);
                }

                var pathLower = path.ToLowerInvariant();
                bool isWindowsFolder = pathLower.Contains("\\windows\\") || pathLower.EndsWith("\\windows");
                bool isSystemFolder = pathLower.Contains("\\system32") || pathLower.Contains("\\syswow64");
                bool isProgramFiles = pathLower.Contains("\\program files\\") || pathLower.Contains("\\program files (x86)\\");
                bool isSteamFolder = pathLower.Contains("\\steam\\") || pathLower.Contains("\\steamapps\\");
                bool isEpicGamesFolder = pathLower.Contains("\\epic games\\");
                bool isGamesFolder = isSteamFolder || isEpicGamesFolder;

                // Track folder size
                if (!folderSizes.ContainsKey(path))
                {
                    folderSizes[path] = new FolderStats { Path = path, Size = 0, FileCount = 0 };
                }

                // Get files
                string[] files;
                try
                {
                    files = Directory.GetFiles(path);
                }
                catch
                {
                    return; // Skip inaccessible directories
                }

                foreach (var file in files)
                {
                    totalFiles++;

                    try
                    {
                        var fileInfo = new FileInfo(file);
                        var extension = fileInfo.Extension.ToLowerInvariant();
                        long size = fileInfo.Length;

                        // Update folder size tracking
                        folderSizes[path].Size += size;
                        folderSizes[path].FileCount++;

                        // Determine category
                        string category = "Other";
                        if (isWindowsFolder || isSystemFolder)
                            category = "System";
                        else if (isGamesFolder)
                            category = "Games";
                        else if (isProgramFiles)
                            category = "Applications";
                        else if (documentExtensions.Contains(extension))
                            category = "Documents";
                        else if (imageExtensions.Contains(extension))
                            category = "Images";
                        else if (videoExtensions.Contains(extension))
                            category = "Videos";
                        else if (musicExtensions.Contains(extension))
                            category = "Music";
                        else if (appExtensions.Contains(extension))
                            category = "Applications";

                        // Update category stats
                        var stats = categoryStats[category];
                        stats.FileCount++;
                        stats.TotalSize += size;

                        // Track extensions
                        if (!string.IsNullOrEmpty(extension))
                        {
                            if (!stats.Extensions.ContainsKey(extension))
                                stats.Extensions[extension] = 0;
                            stats.Extensions[extension]++;
                        }

                        // Track locations
                        var directory = Path.GetDirectoryName(file) ?? "";
                        if (!stats.Locations.ContainsKey(directory))
                            stats.Locations[directory] = 0;
                        stats.Locations[directory] += size;

                        // Check for large files (>100MB)
                        if (size > 100 * 1024 * 1024)
                        {
                            largeFiles.Add(new LargeFileInfo
                            {
                                Name = fileInfo.Name,
                                Path = file,
                                SizeBytes = size,
                                Extension = extension,
                                LastModified = fileInfo.LastWriteTime,
                                LastAccessed = fileInfo.LastAccessTime
                            });
                        }

                        // Check for old files (not accessed in 6+ months, >1MB)
                        var daysSinceAccess = (DateTime.Now - fileInfo.LastAccessTime).Days;
                        if (daysSinceAccess >= 180 && size > 1024 * 1024) // 6 months, >1MB
                        {
                            oldFiles.Add(new OldFileInfo
                            {
                                Name = fileInfo.Name,
                                Path = file,
                                SizeBytes = size,
                                LastAccessed = fileInfo.LastAccessTime,
                                DaysSinceAccessed = daysSinceAccess
                            });
                        }

                        // Check for duplicates (files >1MB only to avoid overhead)
                        if (size > 1024 * 1024 && size < 100 * 1024 * 1024) // Between 1MB and 100MB
                        {
                            try
                            {
                                var hash = CalculateFileHash(file);
                                if (hash != null)
                                {
                                    if (!fileHashes.ContainsKey(hash))
                                        fileHashes[hash] = new List<DuplicateFileInfo>();

                                    fileHashes[hash].Add(new DuplicateFileInfo
                                    {
                                        Path = file,
                                        Name = fileInfo.Name,
                                        LastModified = fileInfo.LastWriteTime
                                    });
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                }

                // Recursively scan subdirectories
                string[] subDirs;
                try
                {
                    subDirs = Directory.GetDirectories(path);
                }
                catch
                {
                    return;
                }

                foreach (var dir in subDirs)
                {
                    DeepScanDirectory(dir, categoryStats, documentExtensions, imageExtensions,
                        videoExtensions, musicExtensions, appExtensions, largeFiles, oldFiles,
                        fileHashes, folderSizes, ref totalFiles, ref totalDirs, progressCallback, startTime);
                }
            }
            catch { }
        }

        // Helper class for tracking category statistics during scan
        private class CategoryStats
        {
            public string Name { get; set; } = "";
            public string Icon { get; set; } = "";
            public string Color { get; set; } = "";
            public long FileCount { get; set; }
            public long TotalSize { get; set; }
            public Dictionary<string, long> Extensions { get; set; } = new Dictionary<string, long>();
            public Dictionary<string, long> Locations { get; set; } = new Dictionary<string, long>();
        }

        private class FolderStats
        {
            public string Path { get; set; } = "";
            public long Size { get; set; }
            public long FileCount { get; set; }
        }

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}
