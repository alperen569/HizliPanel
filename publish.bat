@echo off
rem Self-contained, tek dosya, x64 yayın. (x86 / ARM64 için -r win-x86 / win-arm64)
dotnet publish HizliPanel\HizliPanel.csproj -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false ^
  -p:DebugType=none -o publish\win-x64
echo.
echo Cikti: publish\win-x64\HizliPanel.exe
