# Orquestador desatendido del primer despliegue (autorizado por el usuario, 2026-11-06 00:03):
#  - Reintenta el apply en mexicocentral hasta las 05:00. "Atorado" = 20 min sin ningún avance
#    (sin cambio de paso en GitHub, de estado en Azure ni eventos nuevos en el registro de actividad).
#  - Si a las 05:00 no levantó, cambia AZURE_LOCATION a chilecentral y lo levanta ahí.
#  - Cuando el apply termina bien, lanza Deploy API 0.1.0 y se detiene.
$ErrorActionPreference = 'Continue'
$env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')
Set-Location 'C:\Users\lobop\Desktop\MemoriasClaude\edel\backend-petmate-sdd-aspnetcore'
$repo = 'petmateMMAE/backend-petmate-sdd-aspnetcore'
$rg = 'rg-petmate-prod'; $envName = 'cae-petmate-prod'
$stateAccount = 'stpetmatetf7m3d91ki'
$deadlineMexico = (Get-Date).Date.AddHours(5); if ((Get-Date).Hour -ge 5) { $deadlineMexico = $deadlineMexico.AddDays(1) }
$log = Join-Path $env:TEMP 'petmate-auto.log'
$noReads = "[?!contains(operationName.value,'/read') && !contains(operationName.value,'audit') && !contains(operationName.value,'listKeys') && !contains(operationName.value,'sharedKeys')]"

function L([string]$t) { Add-Content $log "$(Get-Date -Format 'HH:mm:ss') $t" -Encoding UTF8 }
function EnvState { az containerapp env show -n $envName -g $rg --query properties.provisioningState -o tsv 2>$null }
function WaitGone([int]$min) {
    $s = Get-Date
    while (((Get-Date) - $s).TotalMinutes -lt $min) { if (-not (EnvState)) { L 'Ambiente borrado'; return $true }; Start-Sleep 30 }
    L "El ambiente no se borró en $min min (estado $(EnvState))"; return $false
}
function BreakLease {
    foreach ($b in 'petmate-backend/azure.tfstate', 'petmate-backend/atlas.tfstate') {
        $st = az storage blob show --account-name $stateAccount -c tfstate -n $b --auth-mode login --query properties.lease.state -o tsv 2>$null
        if ($st -eq 'leased') { az storage blob lease break --account-name $stateAccount -c tfstate -b $b --auth-mode login 2>$null | Out-Null; L "Liberado el bloqueo de $b" }
    }
}
function LatestRun([string]$wf, [datetime]$after) {
    for ($i = 0; $i -lt 20; $i++) {
        $r = gh run list -R $repo --workflow $wf --limit 1 --json databaseId,createdAt | ConvertFrom-Json
        if ($r -and ([datetime]$r[0].createdAt).ToLocalTime() -gt $after.AddSeconds(-30)) { return $r[0].databaseId }
        Start-Sleep 6
    }
    return $null
}
# Devuelve 'success', 'stuck' o 'failed:<error>'.
function WatchApply([long]$id) {
    $seen = @{}; $last = ''
    $prev = az monitor activity-log list -g $rg --offset 1h --query "$noReads.{id:eventDataId,t:eventTimestamp}" -o json 2>$null | ConvertFrom-Json
    foreach ($p in $prev) { $seen[$p.id] = $true }
    $lastProgress = Get-Date
    if ($prev) { $lastProgress = ($prev | ForEach-Object { ([datetime]$_.t).ToLocalTime() } | Sort-Object | Select-Object -Last 1) }
    L "  Último avance previo: $($lastProgress.ToString('HH:mm:ss'))"
    while ($true) {
        Start-Sleep 30
        $run = gh run view $id -R $repo --json status,conclusion,jobs | ConvertFrom-Json
        $step = ($run.jobs | ForEach-Object { $_.steps } | Where-Object { $_.status -eq 'in_progress' } | Select-Object -First 1).name
        $apps = (az containerapp list -g $rg --query '[].[name,properties.provisioningState]' -o tsv 2>$null | ForEach-Object { $_ -replace "`t", '=' }) -join ' '
        $line = "  GH=$($run.status)/$($run.conclusion) paso='$step' ambiente=$(EnvState) $apps"
        if ($line -ne $last) { L $line; $last = $line; $lastProgress = Get-Date }
        $ops = az monitor activity-log list -g $rg --offset 1h --query "$noReads.{id:eventDataId,op:operationName.localizedValue,st:status.value,res:resourceId,msg:properties.statusMessage}" -o json 2>$null | ConvertFrom-Json
        foreach ($o in $ops) {
            if ($seen.ContainsKey($o.id)) { continue }; $seen[$o.id] = $true
            L "  AZURE $($o.st): $($o.op) [$((($o.res -split '/')[-1]))]$(if ($o.st -eq 'Failed') { ' MOTIVO: ' + $o.msg })"
            $lastProgress = Get-Date
        }
        if ($run.status -eq 'completed') {
            if ($run.conclusion -eq 'success') { return 'success' }
            $err = (gh run view $id -R $repo --log-failed 2>$null | Select-String 'Error:' | Select-Object -First 3 | ForEach-Object { $_.Line.Trim() }) -join ' || '
            return "failed:$err"
        }
        if (((Get-Date) - $lastProgress).TotalMinutes -ge 20) { return 'stuck' }
    }
}

L "== Inicio orquestador (México hasta $($deadlineMexico.ToString('dd HH:mm')), luego Chile) =="
$ok = $false; $attempt = 0; $region = 'chilecentral'
while (-not $ok -and $attempt -lt 12) {
    $attempt++
    if ($region -eq 'mexicocentral' -and (Get-Date) -ge $deadlineMexico) {
        $region = 'chilecentral'
        L '== 05:00 sin éxito en México: cambio a Chile Central =='
        gh variable set AZURE_LOCATION -R $repo --body chilecentral | Out-Null
        if (EnvState) { az containerapp env delete -n $envName -g $rg --yes --no-wait 2>$null; [void](WaitGone 60) }
    }
    $t0 = Get-Date
    $running = gh run list -R $repo --workflow infra.yml --status in_progress --limit 1 --json databaseId | ConvertFrom-Json
    if ($running) { $id = $running[0].databaseId; L "Intento $attempt ($region): adopto el apply en curso, run $id" }
    else {
        $es = EnvState
        if ($es -and $es -ne 'Succeeded') { L "Ambiente en estado ${es}: lo borro antes de reintentar"; az containerapp env delete -n $envName -g $rg --yes --no-wait 2>$null; [void](WaitGone 60) }
        BreakLease
        gh workflow run infra.yml -R $repo --ref main -f action=apply | Out-Null
        $id = LatestRun 'infra.yml' $t0
        L "Intento $attempt ($region): apply lanzado, run $id"
    }
    $r = WatchApply $id
    if ($r -eq 'success') { $ok = $true; L "APPLY OK en $region"; break }
    if ($r -eq 'stuck') {
        L 'Sin avance en 20 min: cancelo el run, borro el ambiente y reintento'
        gh run cancel $id -R $repo | Out-Null; Start-Sleep 30; BreakLease
        if (EnvState) { az containerapp env delete -n $envName -g $rg --yes --no-wait 2>$null; [void](WaitGone 60) }
        continue
    }
    L "APPLY falló: $r"
    if ($r -notmatch 'Managed Environment|managedEnvironments|context deadline|ManagedEnvironment') { L 'Error distinto al del ambiente: me detengo para revisión humana'; break }
    if (EnvState) { az containerapp env delete -n $envName -g $rg --yes --no-wait 2>$null; [void](WaitGone 60) }
}

if ($ok) {
    $t0 = Get-Date
    L 'Deploy API 0.1.0'
    gh workflow run deploy.yml -R $repo --ref main -f version=0.1.0 | Out-Null
    $id = LatestRun 'deploy.yml' $t0
    L "Run $id"
    gh run watch $id -R $repo --interval 30 --exit-status *> $null
    $c = gh run view $id -R $repo --json conclusion -q .conclusion
    L "DEPLOY: $c"
    if ($c -ne 'success') {
        $err = (gh run view $id -R $repo --log-failed 2>$null | Select-String 'error|Error|FAIL' | Select-Object -First 8 | ForEach-Object { $_.Line.Trim() }) -join ' || '
        L "Detalle: $err"
    }
    $url = az containerapp show -n petmate-api -g $rg --query properties.configuration.ingress.fqdn -o tsv 2>$null
    L "URL: https://$url"
}
L '== Fin orquestador =='
