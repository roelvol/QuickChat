$ErrorActionPreference='Stop'
dotnet publish "$PSScriptRoot\src\QuickChat.csproj" -c Release -o "$PSScriptRoot\bin" --nologo
if ($LASTEXITCODE -ne 0) {throw 'Quick Chat compilation failed'}
