<#
.SYNOPSIS
  Regenerate the C# DTOs from contracts/openapi_v1.json at the pinned engine tag.
.DESCRIPTION
  Runs openapi-generator from its Docker image (no host install). Only the models are kept: the transport
  is hand-written in NpcDemo.EngineApi. Output: Assets/Game/EngineApi/Generated/, stamped with the tag.
#>
. "$PSScriptRoot\_engine.ps1"
$GeneratorImage = 'openapitools/openapi-generator-cli:v7.12.0'

$tag  = Get-EngineTag
$sha  = Get-TagSha $tag
$work = Join-Path ([IO.Path]::GetTempPath()) "npcdemo-genapi-$sha"
$out  = Join-Path $RepoRoot 'Assets\Game\EngineApi\Generated'

Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $work | Out-Null
git -C $EngineRepo show "${tag}:contracts/openapi_v1.json" | Set-Content -Encoding utf8 (Join-Path $work 'openapi.json')

docker run --rm -v "${work}:/local" $GeneratorImage generate `
    -i /local/openapi.json -g csharp -o /local/out `
    --global-property models,modelDocs=false,modelTests=false `
    --additional-properties "packageName=NpcDemo.EngineApi.Generated,library=unityWebRequest,nullableReferenceTypes=false"
if ($LASTEXITCODE -ne 0) { throw "openapi-generator failed" }

Remove-Item -Recurse -Force $out -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem -Recurse (Join-Path $work 'out') -Filter *.cs | Copy-Item -Destination $out
Set-Content -Path (Join-Path $out 'GENERATED_FROM.txt') -Value "$tag ($sha) contracts/openapi_v1.json via $GeneratorImage. Do not edit."
Write-Host "DTOs regenerated from $tag into $out"
