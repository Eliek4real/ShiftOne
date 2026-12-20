# Security and local data

Shift One requests administrator access at launch through its embedded Windows manifest. It can create, activate and remove managed power plans. Optional tests can temporarily change Filter Keys or core parking. Refresh trials can change display settings. Review the source before running a build.

The application reads local sensor interfaces and can run installed tools such as the AMD Ryzen Master CLI and RTSS PresentMon. This repository does not bundle those tools. The normal build script compiles the application without starting it.

## Reporting

Please use GitHub private vulnerability reporting if the repository has it enabled. Otherwise open an issue asking the maintainer for a private contact channel. Do not post vulnerabilities, credentials or unredacted diagnostics in public issues.

## Local files

Profiles, language settings, test output and recovery records can live under the ShiftOne, ShiftMode, ShiftCCD, ShiftBench and ShiftLite directories in the current user's Local AppData folder. Older ShiftNight settings may also be read. Diagnostic output can contain process names and display settings. Review logs before sharing. Preserve recovery files until temporary settings have been restored.
