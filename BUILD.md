# Build Beacon on Windows x64

Use Windows with .NET Framework 4.8. Clone this repository or extract the source ZIP.

1. Download [Microsoft Windows SDK Contracts 10.0.22621.2428](https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.contracts/10.0.22621.2428/microsoft.windows.sdk.contracts.10.0.22621.2428.nupkg) from NuGet.
2. Verify the package SHA-256 is `DBEBA07806DACDB38A8F6E4677E2B06C52D79AEAB58E0F5B38191BD41314E416`. Rename the package to contracts.zip and extract it into the sdk folder alongside make.cmd. Confirm sdk/ref/netstandard2.0 contains the WinMD files.
3. Open Command Prompt in the project folder and run `make.cmd`. The .NET Framework compiler embeds the icon, sound and nine edited tutorials in Beacon.exe.
4. Run `start /wait Beacon.exe --test` and then `echo %ERRORLEVEL%`. Zero indicates that the built-in tests passed.
