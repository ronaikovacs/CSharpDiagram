# Publishes a VSIX to the Visual Studio Marketplace with Trusted Publishing (T-0149). Without -Vsix it only fetches and checks the
# tool (the dry run). Needs PowerShell 7; publishing needs a GitHub Actions job with `id-token: write`.
#
# Not `VsixPublisher publish -oidc` from the build's own package: 18.13.1091 fails with VS30063 "You are not authorized" for any
# credential, and older versions send a token exchange the Marketplace refuses (microsoft/vsmarketplace#2310). So this uses
# 18.12.1606 and exchanges the token itself, as `vsce` does. Go back to -oidc once a newer version is known to publish.
param([string]$Vsix)
$ErrorActionPreference = 'Stop'

$toolVersion = '18.12.1606'
$toolSha512 = 'USqvVK+43nKAtT9xx5FCH00xUPudLreGa4GMc886MnUwj98avOvhWgdQPSxZrxaFK75Ubj5q8J69Wa3sYAG2DA==' # packageHash in the nuget.org catalog
$manifest = Join-Path $PSScriptRoot '../../src/Csd.VisualStudio/Marketplace/publishManifest.json' | Resolve-Path

$temp = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { [IO.Path]::GetTempPath() }
$package = Join-Path $temp 'csd-vssdk-buildtools.zip'
$tools = Join-Path $temp "csd-vssdk-buildtools-$toolVersion"
Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.vssdk.buildtools/$toolVersion/microsoft.vssdk.buildtools.$toolVersion.nupkg" -OutFile $package
$sha512 = [Convert]::ToBase64String([Security.Cryptography.SHA512]::HashData([IO.File]::ReadAllBytes($package)))
if ($sha512 -ne $toolSha512) { throw "Microsoft.VSSDK.BuildTools $toolVersion has an unexpected hash: $sha512" }
Expand-Archive $package $tools -Force
$publisher = Join-Path $tools 'tools/vssdk/bin/VsixPublisher.exe'
if (-not (Test-Path $publisher)) { throw "VsixPublisher not found at $publisher" }

# The package may ship a newer MSAL than VsixPublisher asks for (as in madskristensen/publish-marketplace).
$msal = Join-Path (Split-Path $publisher) 'lib/Microsoft.Identity.Client.dll'
if (Test-Path $msal) {
    $msalVersion = [Reflection.AssemblyName]::GetAssemblyName((Resolve-Path $msal)).Version.ToString()
    $ns = 'urn:schemas-microsoft-com:asm.v1'
    $config = [xml](Get-Content "$publisher.config" -Raw)
    $names = [Xml.XmlNamespaceManager]::new($config.NameTable)
    $names.AddNamespace('asm', $ns)
    $binding = $config.SelectSingleNode('/configuration/runtime/asm:assemblyBinding', $names)
    $old = $binding.SelectSingleNode("asm:dependentAssembly[asm:assemblyIdentity/@name='Microsoft.Identity.Client']", $names)
    if ($old) { [void]$binding.RemoveChild($old) }
    $new = $config.CreateElement('dependentAssembly', $ns)
    $new.InnerXml = "<assemblyIdentity xmlns=`"$ns`" name=`"Microsoft.Identity.Client`" publicKeyToken=`"0a613f4dd989e8ae`" culture=`"neutral`" /><bindingRedirect xmlns=`"$ns`" oldVersion=`"0.0.0.0-$msalVersion`" newVersion=`"$msalVersion`" />"
    [void]$binding.AppendChild($new)
    $config.Save((Resolve-Path "$publisher.config").Path)
}

if (-not $Vsix) {
    # Without arguments `publish` lists its flags (and exits with an error code).
    $flags = & $publisher publish 2>&1 | Out-String
    if ($flags -notmatch 'personalAccessToken') { throw "VsixPublisher $toolVersion does not run: $flags" }
    Write-Output "VsixPublisher $toolVersion is ready."
    exit 0
}

$Vsix = (Resolve-Path $Vsix).Path
if (-not $env:ACTIONS_ID_TOKEN_REQUEST_URL) { throw 'Publishing needs a GitHub Actions job with id-token: write.' }
$oidc = Invoke-RestMethod "$env:ACTIONS_ID_TOKEN_REQUEST_URL&audience=marketplace.visualstudio.com" -Headers @{ Authorization = "Bearer $env:ACTIONS_ID_TOKEN_REQUEST_TOKEN" }
Write-Output "::add-mask::$($oidc.value)"
$exchange = Invoke-RestMethod 'https://marketplace.visualstudio.com/_apis/gallery/token?api-version=7.2-preview.1' -Method Post -ContentType 'application/json' `
    -Headers @{ Authorization = "FederatedToken $($oidc.value)"; Accept = 'application/json'; 'X-Market-CI-Provider' = 'github-actions' } `
    -Body (@{ publisherName = (Get-Content $manifest -Raw | ConvertFrom-Json).publisher } | ConvertTo-Json)
if (-not $exchange.credential) { throw 'The Marketplace returned no credential.' }
Write-Output "::add-mask::$($exchange.credential)"

& $publisher publish -payload $Vsix -publishManifest $manifest -personalAccessToken $exchange.credential
exit $LASTEXITCODE
