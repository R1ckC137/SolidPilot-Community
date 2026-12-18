param([string]$Python="$PSScriptRoot\.venv\Scripts\python.exe")
$ErrorActionPreference='Stop'
$old=$env:PYTHONUTF8
Push-Location $PSScriptRoot
try {
    $env:PYTHONUTF8='1'
    & $Python -B -c "import ezdxf, httpx, dotenv, jsonschema; from mcp.server import MCPServer"
    if ($LASTEXITCODE) {throw 'Missing Python dependencies.'}
    foreach ($test in 'adapters/claude/tests/test_execution_client_http.py','adapters/claude/tests/test_schema_contract.py','cad-planner/drawing/tests/test_draw_contract.py','compiler/solidworks/pycompiler/tests/test_compiler.py','compiler/solidworks/pycompiler/tests/test_ir_schema_contract.py') {
        & $Python -B $test
        if ($LASTEXITCODE) {throw "Failed: $test"}
    }
} finally {Pop-Location; $env:PYTHONUTF8=$old}
