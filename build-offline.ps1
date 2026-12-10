# Build index-offline.html: a single file that runs without internet.
# three.js, addons, three-mesh-bvh go into the import map as data: URLs;
# occt-import-js (JS + WASM) is embedded as base64 and turned into blob URLs at runtime.
# Libraries are cached in offline-lib\ (downloaded once). Run again after every change to index.html.
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$lib  = Join-Path $here 'offline-lib'
New-Item -ItemType Directory -Force $lib | Out-Null
$src = [ordered]@{
  'three.module.js'          = 'https://cdn.jsdelivr.net/npm/three@0.170.0/build/three.module.js'
  'OrbitControls.js'         = 'https://cdn.jsdelivr.net/npm/three@0.170.0/examples/jsm/controls/OrbitControls.js'
  'TransformControls.js'     = 'https://cdn.jsdelivr.net/npm/three@0.170.0/examples/jsm/controls/TransformControls.js'
  'STLLoader.js'             = 'https://cdn.jsdelivr.net/npm/three@0.170.0/examples/jsm/loaders/STLLoader.js'
  'three-mesh-bvh.module.js' = 'https://cdn.jsdelivr.net/npm/three-mesh-bvh@0.8.3/build/index.module.js'
  'occt-import-js.js'        = 'https://cdn.jsdelivr.net/npm/occt-import-js@0.0.23/dist/occt-import-js.js'
  'occt-import-js.wasm'      = 'https://cdn.jsdelivr.net/npm/occt-import-js@0.0.23/dist/occt-import-js.wasm'
}
foreach ($k in $src.Keys) {
  $f = Join-Path $lib $k
  if (-not (Test-Path $f)) { Invoke-WebRequest $src[$k] -OutFile $f -UseBasicParsing }
}
function B64($name) { [Convert]::ToBase64String([IO.File]::ReadAllBytes((Join-Path $lib $name))) }
function Js($name)  { 'data:text/javascript;base64,' + (B64 $name) }

$utf8 = New-Object Text.UTF8Encoding $false
$html = [IO.File]::ReadAllText((Join-Path $here 'index.html'), $utf8)

function Rep([string]$old, [string]$new) {
  $i = $script:html.IndexOf($old)
  if ($i -lt 0 -or $script:html.IndexOf($old, $i + 1) -ge 0) { throw "Not found exactly once: $old" }
  $script:html = $script:html.Substring(0, $i) + $new + $script:html.Substring($i + $old.Length)
}

# 1. Import map
$s = $html.IndexOf('<script type="importmap">'); $e = $html.IndexOf('</script>', $s) + 9
$map = @"
<script type="importmap">
{"imports":{
  "three":"$(Js 'three.module.js')",
  "three/addons/controls/OrbitControls.js":"$(Js 'OrbitControls.js')",
  "three/addons/controls/TransformControls.js":"$(Js 'TransformControls.js')",
  "three/addons/loaders/STLLoader.js":"$(Js 'STLLoader.js')",
  "three-mesh-bvh":"$(Js 'three-mesh-bvh.module.js')"
}}
</script>
<script type="text/plain" id="occtJs">$(B64 'occt-import-js.js')</script>
<script type="text/plain" id="occtWasm">$(B64 'occt-import-js.wasm')</script>
"@
$html = $html.Substring(0, $s) + $map + $html.Substring($e)

# 2. OCCT from embedded blobs
Rep "const OCCT = 'https://cdn.jsdelivr.net/npm/occt-import-js@0.0.23/dist/';" @'
const OCCT = (() => {
  const blob = (id, type) => { const s = atob(document.getElementById(id).textContent), b = new Uint8Array(s.length);
    for (let i = 0; i < s.length; i++) b[i] = s.charCodeAt(i);
    return URL.createObjectURL(new Blob([b], { type })); };
  return { js: blob('occtJs', 'text/javascript'), wasm: blob('occtWasm', 'application/wasm') };
})();
'@
Rep "importScripts(OCCT + 'occt-import-js.js'); occt = await occtimportjs({ locateFile: f => OCCT + f });" `
    "importScripts(OCCT.js); occt = await occtimportjs({ locateFile: f => OCCT.wasm });"

Rep 'lần đầu nạp STEP cần mạng để tải bộ đọc OpenCascade (~10 MB)' 'bản offline: bộ đọc OpenCascade nằm sẵn trong file, không cần mạng'
if ($html -match 'https://cdn\.jsdelivr') { throw 'Still has a CDN link' }
$out = Join-Path $here 'index-offline.html'
[IO.File]::WriteAllText($out, $html, $utf8)
'{0}  {1:N1} MB' -f $out, ((Get-Item $out).Length / 1MB)
