TIMEBEACON - PORTABLE WINDOWS BUILD

This self-contained Windows x64 build includes the required .NET runtime.

INSTALL

1. Extract the entire ZIP before running the application.
2. Move the extracted folder to a permanent location, such as:
      C:\Users\<name>\AppData\Local\Programs\TimeBeacon
3. Double-click TimeBeacon.exe.
4. Enable Start when I sign in from TimeBeacon Settings if desired.

If Microsoft Defender SmartScreen warns about an unknown publisher, confirm that the
file came from the expected TimeBeacon GitHub Release before choosing More info and
Run anyway. Production releases should be code-signed before broad distribution.

REMOVE THE PORTABLE BUILD

1. Turn off Start when I sign in inside TimeBeacon Settings.
2. Close TimeBeacon.
3. Delete the extracted application folder.
4. To also remove local settings and history, delete:
      %LOCALAPPDATA%\TimeBeacon
