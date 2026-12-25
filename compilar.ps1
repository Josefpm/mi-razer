# Crea "Mi Razer <versión>.exe" (español) y "My Razer <version>.exe" (English)
# con el compilador que ya trae Windows / with the compiler that ships with Windows.
$src = "$PSScriptRoot\src"
$version = [regex]::Match([IO.File]::ReadAllText("$src\Programa.cs"), 'Version = "([\d.]+)"').Groups[1].Value
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$fallo = 0
foreach ($v in @(@('Mi Razer', 'ESPANOL'), @('My Razer', 'INGLES'))) {
    & "$net\csc.exe" /nologo /target:winexe /optimize /codepage:65001 "/define:$($v[1])" "/lib:$net\WPF" `
        /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll `
        /r:System.Windows.Forms.dll /r:System.Drawing.dll `
        "/win32icon:$src\icono.ico" "/resource:$src\icono.ico,icono.ico" "/out:$PSScriptRoot\$($v[0]) $version.exe" (Get-ChildItem "$src\*.cs").FullName
    if ($LASTEXITCODE) { $fallo = 1 } else { "OK: $($v[0]) $version.exe" }
}
exit $fallo