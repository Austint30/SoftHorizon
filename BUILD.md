# Building the Windows app

Use the .NET 10 SDK on Windows x64. Copy the native x64 SimConnect.dll from the Microsoft Flight Simulator 2024 SDK into this directory before publishing. The review build uses SDK 1.8.3.

Run dotnet publish -c Release. The publish folder contains one executable with the Windows desktop runtime and SimConnect client bundled. Native libraries are extracted by .NET on launch. The source tree excludes the Microsoft client binary.

The application uses a per-user settings file at %LOCALAPPDATA%\SoftHorizon\settings.json. It starts unarmed and registers a Windows keyboard shortcut for the lifetime of the process. A simulator restart is unnecessary.

For a review flight, confirm the default values, switch smoothing on and off, check the pause transition, change the shortcut, and relaunch to verify saved preferences. Check the monitor and VR separately. This is an unsigned private review build.
