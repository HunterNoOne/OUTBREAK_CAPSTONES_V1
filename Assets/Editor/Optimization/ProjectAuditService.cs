using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor.Optimization
{
    public static class ProjectAuditService
    {
        private const string ReportRelativePath = "Docs/Optimization_Audit_Report.md";
        private const int HighPolyTriangleThreshold = 50000;
        private const long LargeUnusedBytesThreshold = 5 * 1024 * 1024;

        public static string GenerateFullAuditReport()
        {
            var buildScenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            var usedAssets = new HashSet<string>(
                AssetDatabase.GetDependencies(buildScenes, recursive: true),
                StringComparer.OrdinalIgnoreCase);

            foreach (var guid in AssetDatabase.FindAssets(string.Empty, new[] { "Assets/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
                    continue;

                usedAssets.Add(path);
                foreach (var dep in AssetDatabase.GetDependencies(path, recursive: true))
                    usedAssets.Add(dep);
            }

            var allAssetPaths = AssetDatabase.GetAllAssetPaths()
                .Where(p => p.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) && !AssetDatabase.IsValidFolder(p))
                .ToList();

            var heavyUsed = new List<(string path, long bytes)>();
            var heavyUnused = new List<(string path, long bytes)>();
            var unusedScenes = new List<(string path, long bytes)>();
            var highPolyMeshes = new List<(string path, int triangles, long bytes)>();
            var misconfiguredNativePlugins = new List<string>();

            foreach (string path in allAssetPaths)
            {
                long bytes = GetFileSizeSafe(path);
                bool isUsed = usedAssets.Contains(path);

                if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) && !buildScenes.Contains(path, StringComparer.OrdinalIgnoreCase))
                {
                    unusedScenes.Add((path, bytes));
                    continue;
                }

                if (isUsed)
                {
                    heavyUsed.Add((path, bytes));
                }
                else if (bytes >= LargeUnusedBytesThreshold && !AssetOptimizationRules.IsExcludedPath(path))
                {
                    heavyUnused.Add((path, bytes));
                }

                if (path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
                {
                    int triCount = CountModelTriangles(path);
                    if (triCount >= HighPolyTriangleThreshold)
                        highPolyMeshes.Add((path, triCount, bytes));
                }

                if (path.EndsWith(".so", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".a", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".srcaar", StringComparison.OrdinalIgnoreCase))
                {
                    var pluginImporter = AssetImporter.GetAtPath(path) as PluginImporter;
                    if (pluginImporter != null && pluginImporter.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64))
                        misconfiguredNativePlugins.Add(path);
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("# OUTBREAK Project Optimization Audit Report");
            sb.AppendLine();
            sb.AppendLine($"Generated: `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`");
            sb.AppendLine($"Build Scenes ({buildScenes.Length}): {string.Join(", ", buildScenes.Select(s => $"`{Path.GetFileName(s)}`"))}");
            sb.AppendLine();

            sb.AppendLine("## 1. Top 30 Heaviest Assets Used in Build");
            sb.AppendLine("| Size (MB) | Asset Path |");
            sb.AppendLine("| ---: | :--- |");
            foreach (var item in heavyUsed.OrderByDescending(x => x.bytes).Take(30))
                sb.AppendLine($"| {BytesToMb(item.bytes):F2} | `{item.path}` |");
            sb.AppendLine();

            sb.AppendLine($"## 2. High-Poly 3D Models (>= {HighPolyTriangleThreshold:N0} Triangles — Recommended for Blender Decimation)");
            sb.AppendLine("| Triangles | Size (MB) | Used in Build | Asset Path |");
            sb.AppendLine("| ---: | ---: | :---: | :--- |");
            foreach (var item in highPolyMeshes.OrderByDescending(x => x.triangles))
                sb.AppendLine($"| {item.triangles:N0} | {BytesToMb(item.bytes):F2} | {(usedAssets.Contains(item.path) ? "Yes" : "No")} | `{item.path}` |");
            sb.AppendLine();

            sb.AppendLine($"## 3. Unreferenced Scenes Not in Build Settings ({unusedScenes.Count})");
            sb.AppendLine("| Size (MB) | Scene Path |");
            sb.AppendLine("| ---: | :--- |");
            foreach (var item in unusedScenes.OrderByDescending(x => x.bytes))
                sb.AppendLine($"| {BytesToMb(item.bytes):F2} | `{item.path}` |");
            sb.AppendLine();

            sb.AppendLine("## 4. Large Unreferenced Assets (>= 5 MB — Safe Candidates to Review/Delete)");
            sb.AppendLine("| Size (MB) | Asset Path |");
            sb.AppendLine("| ---: | :--- |");
            foreach (var item in heavyUnused.OrderByDescending(x => x.bytes).Take(50))
                sb.AppendLine($"| {BytesToMb(item.bytes):F2} | `{item.path}` |");
            sb.AppendLine();

            sb.AppendLine("## 5. Non-Windows Native Plugins Enabled for StandaloneWindows64");
            if (misconfiguredNativePlugins.Count == 0)
            {
                sb.AppendLine("All `.so`, `.a`, `.bundle`, `.srcaar` plugins are properly excluded from Windows x64 builds.");
            }
            else
            {
                foreach (string p in misconfiguredNativePlugins)
                    sb.AppendLine($"- `{p}`");
            }

            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), ReportRelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);

            return fullPath;
        }

        private static long GetFileSizeSafe(string assetPath)
        {
            try
            {
                string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
                return File.Exists(fullPath) ? new FileInfo(fullPath).Length : 0;
            }
            catch
            {
                return 0;
            }
        }

        private static int CountModelTriangles(string assetPath)
        {
            int total = 0;
            foreach (var obj in AssetDatabase.LoadAllAssetRepresentationsAtPath(assetPath))
            {
                if (obj is Mesh mesh)
                    total += mesh.triangles.Length / 3;
            }
            return total;
        }

        private static double BytesToMb(long bytes) => bytes / (1024.0 * 1024.0);
    }
}
