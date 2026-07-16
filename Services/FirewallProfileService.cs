using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace FirewallManager.Services
{
    public class FirewallProfileService
    {
        private static FirewallProfileService _instance;
        public static FirewallProfileService Instance => _instance ??= new FirewallProfileService();

        public enum ProfileType
        {
            Custom,
            StrictPublic,
            HomeTrusted,
            GamingMedia,
            ShieldUp
        }

        public async Task ApplyProfile(ProfileType profile)
        {
            switch (profile)
            {
                case ProfileType.StrictPublic:
                    await DisableGroup("File and Printer Sharing");
                    await DisableGroup("Network Discovery");
                    await DisableGroup("Remote Desktop");
                    break;
                case ProfileType.HomeTrusted:
                    await EnableGroup("File and Printer Sharing");
                    await EnableGroup("Network Discovery");
                    break;
                case ProfileType.GamingMedia:
                    await EnableGroup("Network Discovery");
                    await EnableGroup("Cast to Device");
                    break;
                case ProfileType.ShieldUp:
                    await ApplyShieldUp();
                    break;
            }
        }

        private async Task ApplyShieldUp()
        {
            // Bulk disable all grouped rules, then re-enable whitelisted ones
            string script = @"
$ErrorActionPreference = 'SilentlyContinue';
Get-NetFirewallRule | Where-Object { $_.DisplayGroup -ne $null } | Set-NetFirewallRule -Enabled False;
Get-NetFirewallRule -DisplayGroup 'mDNS' | Set-NetFirewallRule -Enabled True;
Get-NetFirewallRule -DisplayGroup 'Core Networking' | Set-NetFirewallRule -Enabled True;
";
            await RunPowershellAsync(script);
        }

        private async Task EnableGroup(string group)
        {
            await RunPowershellAsync($"Set-NetFirewallRule -DisplayGroup '{group}' -Enabled True");
        }

        private async Task DisableGroup(string group)
        {
            await RunPowershellAsync($"Set-NetFirewallRule -DisplayGroup '{group}' -Enabled False");
        }

        private Task<string> RunPowershellAsync(string script)
        {
            return Task.Run(() =>
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-Command \"{script}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true
                    };
                    var p = Process.Start(psi);
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();
                    return output;
                }
                catch { return ""; }
            });
        }
    }
}
