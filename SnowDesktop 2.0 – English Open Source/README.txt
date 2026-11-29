SNOWDESKTOP 2.0 — English edition
Windows 10 / 11 (64-bit)

SnowDesktop adds falling snow to your desktop. Snow accumulates on window
edges and the taskbar, slides off moving windows, and melts gradually.
The overlay is click-through and can hide on monitors with maximized apps.
The English edition translates the interface, builder messages and docs.
The snow physics and underlying application logic are unchanged.

RUN THE APPLICATION
1. Close any running copy of SnowDesktop from its system tray icon.
2. Extract the entire ZIP into a regular folder.
3. Prefer building from the provided C# source using the instructions in
   SOURCE_AND_VERIFICATION.txt. An optional GUI builder is also included.
4. After building, run SnowDesktop.exe. It runs without a console window.
5. Right-click its system tray icon to change settings or exit.

OPTIONAL GUI BUILDER
Create_SnowDesktop.exe compiles the adjacent SnowDesktop.cs using the
Windows .NET Framework compiler and automatically launches the result.
If compilation fails, see Build.log. Close any running copy before building.
No internet or administrator privileges are required for normal operation.
.NET Framework 4.x and its compiler must be available to build the app.
The final application needs .NET Framework but not the source or compiler.

SECURITY NOTE
The earlier Polish GUI builder received 4/65 detections on VirusTotal.
This English builder is a newly compiled, unsigned executable. It has not
been scanned by VirusTotal or tested on Windows in this environment.
Do not disable antivirus protection. Building directly from inspected
source using the official Microsoft compiler is the preferred option.
