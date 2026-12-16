# Detener si hay algún error grave
$ErrorActionPreference = "Stop"

# Cargar rutas de Git y .NET para sesiones SSH
$env:Path += ";C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\TeamFoundation\Team Explorer\Git\cmd;C:\Program Files\dotnet"

# 1. Ir a la carpeta del proyecto
$RepoDir = "C:\Users\fran1\Desktop\TFG\MaxInterventioonK-Subsets"
Set-Location $RepoDir

Write-Output "=== INICIANDO: $(Get-Date) ==="

# 2. Descargar cambios de Git
Write-Output "Descargando cambios..."
git pull origin main --no-edit

# 3. Compilar y ejecutar el proyecto C# (.NET Framework 4.7.2)
Write-Output "Compilando proyecto..."
dotnet build "$RepoDir\MaxInterventioonK-Subsets\MaxInterventioonK-Subsets.csproj" --configuration Release

Write-Output "Ejecutando proyecto (esto tardara unos minutos)..."
Set-Location "$RepoDir\MaxInterventioonK-Subsets\bin\Release"
.\MaxInterventioonK-Subsets.exe

# Volver a la raíz del repositorio antes de hacer git add
Set-Location $RepoDir

# 4. Subir los resultados a Git
Write-Output "Subiendo resultados al Git..."
git add .
# Solo hace commit y push si realmente se generaron archivos nuevos o modificados
if (git status --porcelain) {
    git commit -m "Resultados ejecucion remota $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
    git push
    Write-Output "Cambios subidos correctamente."
} else {
    Write-Output "No hubo cambios nuevos para subir."
}

Write-Output "=== FINALIZADO: $(Get-Date) ==="

