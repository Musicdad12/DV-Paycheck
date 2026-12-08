# DV Paycheck

DV Paycheck is a Derail Valley mod that defers completed-job wages until payday at Home.

[Download the 1.0.0 ZIP](DV_Paycheck_1.0.0.zip) and install it through Unity Mod Manager. If you used a 1.0.x test build, uninstall that build before installing this release. Pending wages are stored in the game save.

The Order Validator prints the standard job report and puts a small receipt in the cash outlet. Pick up and store your paycheck from the kitchen table at Home to deposit outstanding wages in your wallet.

## Source code

The `src/` directory contains the current 1.0.1 source, including the narrower
validator receipt, the original payroll and Home deposit logic, artwork,
and build scripts. The ZIP linked above is the initial 1.0.0 release.

### Build from source

Install Derail Valley and Unity Mod Manager, and have a Windows Unity Editor
installation containing the .NET SDK (or an equivalent compatible Roslyn SDK).

In PowerShell, from the repository root:

```powershell
.\src\Build.ps1 -Game 'C:\Program Files (x86)\Steam\steamapps\common\Derail Valley' -Sdk 'C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\DotNetSdk'
```

Adjust those paths to your installations. The script compiles against locally
installed game and Unity Mod Manager assemblies and generates the receipt font
and signature artwork using Consolas and Segoe Script. Its default output is
`src/release/DV Paycheck/`. ZIP that folder for Unity Mod Manager, or copy the
folder into the game's `Mods` directory.

Game assemblies are referenced locally and are not distributed with the source.
The included verification code checks artwork and game inventory/cash outlet
behavior in an isolated test setup.
