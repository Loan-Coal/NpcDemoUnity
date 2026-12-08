<#
.SYNOPSIS
  Regenerate the C# DTOs from contracts/openapi_v1.json at the pinned engine tag.
.DESCRIPTION
  Runs openapi-generator from its Docker image (no host install). Only the models and the two support
  classes they need are generated: the transport is hand-written in NpcDemo.EngineApi.
  Output: Assets/Game/EngineApi/Generated/, stamped with the tag.
#>
. "$PSScriptRoot\_engine.ps1"
$GeneratorImage = 'openapitools/openapi-generator-cli:v7.12.0'
$SupportFiles   = 'OpenAPIDateConverter.cs:AbstractOpenAPISchema.cs'

$tag  = Get-EngineTag
$sha  = Get-TagSha $tag
$work = Join-Path ([IO.Path]::GetTempPath()) "npcdemo-genapi-$sha"
$out  = Join-Path $RepoRoot 'Assets\Game\EngineApi\Generated'

Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $work | Out-Null
git -C $EngineRepo show "${tag}:contracts/openapi_v1.json" | Set-Content -Encoding utf8 (Join-Path $work 'openapi.json')

docker run --rm -v "${work}:/local" $GeneratorImage generate `
    -i /local/openapi.json -g csharp -o /local/out `
    --global-property "models,modelDocs=false,modelTests=false,supportingFiles=$SupportFiles" `
    --additional-properties "packageName=NpcDemo.EngineApi.Generated,library=unityWebRequest,nullableReferenceTypes=false"
if ($LASTEXITCODE -ne 0) { throw "openapi-generator failed" }

# Keep the .meta files, so regenerating leaves the Unity GUIDs of unchanged models alone.
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out -File | Where-Object { $_.Extension -ne '.meta' } | Remove-Item -Force
Get-ChildItem -Recurse (Join-Path $work 'out') -Filter *.cs | Copy-Item -Destination $out
# v7.12.0 bug: an anyOf model's base list ends in a dangling comma ("AbstractOpenAPISchema, "), which does not compile.
Get-ChildItem $out -Filter *.cs | ForEach-Object {
    $code  = [IO.File]::ReadAllText($_.FullName)
    $fixed = $code -replace '(?m)(: AbstractOpenAPISchema),[ \t]*(?=\r?$)', '$1'
    if ($fixed -cne $code) { [IO.File]::WriteAllText($_.FullName, $fixed) }
}
Set-Content -Path (Join-Path $out 'GENERATED_FROM.txt') -Value "$tag ($sha) contracts/openapi_v1.json via $GeneratorImage. Do not edit."
# A model the spec dropped leaves its .meta behind.
Get-ChildItem $out -Filter *.meta | Where-Object { -not (Test-Path ($_.FullName -replace '\.meta$', '')) } | Remove-Item -Force
Write-Host "DTOs regenerated from $tag into $out"
