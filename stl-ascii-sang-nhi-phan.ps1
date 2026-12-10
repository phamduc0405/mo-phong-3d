# Chuyen STL dang chu (ASCII) sang STL nhi phan (binary), gop moi "solid" vao mot file.
# Dung khi phan mem xem STL (vd fstl) chi doc solid dau tien cua file ASCII nhieu solid.
# Cach chay:
#   powershell -ExecutionPolicy Bypass -File stl-ascii-sang-nhi-phan.ps1 -In "duong-dan.stl" [-Out "ket-qua.stl"]
param([Parameter(Mandatory)][string]$In, [string]$Out)
if (-not $Out) { $Out = [IO.Path]::Combine([IO.Path]::GetDirectoryName($In), [IO.Path]::GetFileNameWithoutExtension($In) + "-binary.stl") }
Add-Type -TypeDefinition @"
using System; using System.IO; using System.Text; using System.Globalization;
public static class StlAsciiToBinary {
  public static string Run(string inPath, string outPath) {
    var ci = CultureInfo.InvariantCulture; float[] b = new float[12]; int v = 0; uint tri = 0, solids = 0;
    using (var r = new StreamReader(inPath, Encoding.ASCII, false, 1 << 20))
    using (var w = new BinaryWriter(File.Create(outPath))) {
      var hdr = new byte[80]; var h = Encoding.ASCII.GetBytes("binary STL converted from ASCII"); Array.Copy(h, hdr, h.Length);
      w.Write(hdr); w.Write((uint)0);
      string line;
      while ((line = r.ReadLine()) != null) {
        string t = line.Trim();
        if (t.StartsWith("solid")) solids++;
        else if (t.StartsWith("facet normal")) {
          var p = t.Substring(12).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
          for (int i = 0; i < 3; i++) b[i] = float.Parse(p[i], NumberStyles.Float, ci); v = 0;
        } else if (t.StartsWith("vertex")) {
          var p = t.Substring(6).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
          for (int i = 0; i < 3; i++) b[3 + v * 3 + i] = float.Parse(p[i], NumberStyles.Float, ci); v++;
        } else if (t.StartsWith("endfacet")) {
          for (int i = 0; i < 12; i++) w.Write(b[i]); w.Write((ushort)0); tri++;
        }
      }
      w.Seek(80, SeekOrigin.Begin); w.Write(tri);
    }
    return "solid: " + solids + ", tam giac: " + tri;
  }
}
"@
$sw = [Diagnostics.Stopwatch]::StartNew()
$res = [StlAsciiToBinary]::Run((Resolve-Path -LiteralPath $In).Path, $Out)
"$res | $Out | {0:N1} MB | {1:N1} s" -f ((Get-Item -LiteralPath $Out).Length / 1MB), $sw.Elapsed.TotalSeconds
