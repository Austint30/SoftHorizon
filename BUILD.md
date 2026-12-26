# Build Soft Horizon on Windows x64

Install the .NET 10 SDK and Visual Studio 2022 with Desktop development with C++, MSVC v143, its redistributables and the Windows SDK. Copy the native x64 SimConnect.dll from the Microsoft Flight Simulator 2024 SDK into this directory. The private build uses SDK 1.8.3.

Run .\publish.cmd from this directory. The script builds the native Windows controls and publishes one executable using Native AOT. The release uses the Windows system runtime where available and embeds the three Visual C++ runtime components needed by SimConnect as a fallback. The app extracts the simulator client and any needed fallback DLLs under %LOCALAPPDATA%\SoftHorizon\runtime. Preferences are stored in %LOCALAPPDATA%\SoftHorizon\settings.json.

The UI uses standard Win32 controls. Slider painting uses the system accent and the values in Microsoft's [WinUI slider resources](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/CommonStyles/Slider_themeresources.xaml) and [theme resources](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/CommonStyles/Common_themeresources.xaml). If the selected accent is too close to the slider ring, it falls back to blue. High contrast uses native controls. The DarkMode_Explorer theme name is Windows-version dependent.

Launch SoftHorizon.exe --preview to review the layout without connecting to the simulator or saving changes. For a live check, exit previous versions, open a flight, test the shortcut and pause behavior and compare the cockpit on screen and in VR. This private review build is unsigned.
