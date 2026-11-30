<#
.SYNOPSIS
    Ativa skills do catalogo oficial da Unity (vendor/unity-skills) neste repositorio.

.DESCRIPTION
    As 35 skills oficiais ficam vendorizadas em vendor/unity-skills/skills e NAO sao
    carregadas automaticamente. "add" copia a skill para .agents/skills, onde os agentes
    a descobrem; "remove" apaga apenas skills marcadas como vindas do vendor (marcador
    .upstream), para nunca apagar um skill escrito no proprio repositorio.

.EXAMPLE
    pwsh tools/unity-skills.ps1 list
    pwsh tools/unity-skills.ps1 add urp-postprocessing
    pwsh tools/unity-skills.ps1 remove urp-postprocessing
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet('list', 'add', 'remove', 'update')]
    [string]$Command = 'list',

    [Parameter(Position = 1)]
    [string]$Name
)

$ErrorActionPreference = 'Stop'

$repoRoot   = Split-Path -Parent $PSScriptRoot
$vendorRoot = Join-Path $repoRoot 'vendor/unity-skills/skills'
$skillsRoot = Join-Path $repoRoot '.agents/skills'
$markerName = '.upstream'

if (-not (Test-Path $vendorRoot)) {
    Write-Error "Vendor nao encontrado em '$vendorRoot'. Veja vendor/unity-skills/UPSTREAM.md."
    exit 1
}

function Get-VendorSkills {
    Get-ChildItem $vendorRoot -Directory | Sort-Object Name
}

function Get-Description([string]$skillPath) {
    $file = Join-Path $skillPath 'SKILL.md'
    if (-not (Test-Path $file)) { return '' }
    $lines = Get-Content $file -TotalCount 40
    $start = -1
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^description:\s*(.*)$') { $start = $i; break }
    }
    if ($start -lt 0) { return '' }
    $value = $matches[1].Trim()
    if ($value -and $value -notmatch '^[|>]') { return $value }
    $collected = @()
    for ($i = $start + 1; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^\S') { break }
        if ($lines[$i].Trim()) { $collected += $lines[$i].Trim() }
    }
    return ($collected -join ' ')
}

switch ($Command) {
    'list' {
        $vendored = Get-VendorSkills
        $active   = @(Get-ChildItem $skillsRoot -Directory -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name)
        Write-Host "Catalogo vendorizado ($($vendored.Count) skills) - [x] = ja ativa em .agents/skills`n"
        foreach ($skill in $vendored) {
            $mark = if ($active -contains $skill.Name) { '[x]' } else { '[ ]' }
            $desc = Get-Description $skill.FullName
            if ($desc.Length -gt 110) { $desc = $desc.Substring(0, 110) + '...' }
            Write-Host ("{0} {1,-44} {2}" -f $mark, $skill.Name, $desc)
        }
        Write-Host "`nAtivar: pwsh tools/unity-skills.ps1 add <nome>"
    }

    'add' {
        if (-not $Name) { Write-Error 'Informe o nome: pwsh tools/unity-skills.ps1 add <nome>'; exit 1 }
        $source = Join-Path $vendorRoot $Name
        if (-not (Test-Path $source)) {
            Write-Error "Skill '$Name' nao esta no vendor. Use 'list' para ver as disponiveis."
            exit 1
        }
        $target = Join-Path $skillsRoot $Name
        if (Test-Path $target) {
            Write-Error "'$Name' ja existe em .agents/skills (propria ou ja ativada). Nada a fazer."
            exit 1
        }
        New-Item -ItemType Directory -Force -Path $skillsRoot | Out-Null
        Copy-Item $source $target -Recurse
        Push-Location $repoRoot
        try { $commit = git rev-parse --short HEAD } finally { Pop-Location }
        Set-Content -Path (Join-Path $target $markerName) -Value "vendor/unity-skills @ $commit" -NoNewline
        Write-Host "Ativada: .agents/skills/$Name (origem: Unity-Technologies/skills)"
        Write-Host 'Revise o SKILL.md e adapte numeros/caminhos ao projeto antes de confiar nele.'
    }

    'remove' {
        if (-not $Name) { Write-Error 'Informe o nome: pwsh tools/unity-skills.ps1 remove <nome>'; exit 1 }
        $target = Join-Path $skillsRoot $Name
        if (-not (Test-Path $target)) { Write-Error "'$Name' nao esta ativa em .agents/skills."; exit 1 }
        if (-not (Test-Path (Join-Path $target $markerName))) {
            Write-Error "'$Name' nao veio do vendor (sem marcador $markerName). Recusando apagar um skill proprio."
            exit 1
        }
        Remove-Item $target -Recurse -Force
        Write-Host "Removida: .agents/skills/$Name (continua disponivel em vendor/unity-skills)."
    }

    'update' {
        Write-Host 'Atualizar o vendor (resumo; detalhes em vendor/unity-skills/UPSTREAM.md):'
        Write-Host '  1. git clone --depth 1 https://github.com/Unity-Technologies/skills $env:TEMP/unity-skills-src'
        Write-Host '  2. diff entre $env:TEMP/unity-skills-src/skills e vendor/unity-skills/skills  # revise'
        Write-Host '  3. copie skills/ e LICENSE.md; atualize o commit em UPSTREAM.md neste PR'
    }
}
