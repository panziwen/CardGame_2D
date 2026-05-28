#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class AssetsScriptDistillTool
{
    private const string SourceRoot = "Assets/Script";
    private const string OutputPath = "Assets/docs/distilled/DISTILLED_ASSETS_SCRIPT_CODE.md";

    private static readonly Regex TypeDeclarationRegex = new Regex(
        @"^\s*(?:(?:public|private|protected|internal|static|abstract|sealed|partial|new)\s+)*(class|struct|enum|interface)\s+([A-Za-z_][A-Za-z0-9_]*)(?:\s*:\s*([^{]+))?",
        RegexOptions.Compiled);

    private static readonly Regex MenuItemRegex = new Regex(
        @"MenuItem\s*\(\s*""([^""]+)""",
        RegexOptions.Compiled);

    [MenuItem("Tools/CardGame/Docs/Distill Assets Script Code")]
    public static void DistillAssetsScriptCode()
    {
        if (!TryDistill(out var outputPath))
            return;

        Debug.Log($"[Distill] Assets Script code distilled: {outputPath}");
    }

    // Batchmode entry point.
    public static void DistillAssetsScriptCodeBatch()
    {
        if (!TryDistill(out var outputPath))
            throw new Exception("[Distill] Failed to distill Assets/Script code.");

        Debug.Log($"[Distill] Batch distill complete: {outputPath}");
    }

    private static bool TryDistill(out string outputPath)
    {
        outputPath = OutputPath;

        if (!Directory.Exists(SourceRoot))
        {
            Debug.LogError($"[Distill] Source root not found: {SourceRoot}");
            return false;
        }

        var files = Directory.GetFiles(SourceRoot, "*.cs", SearchOption.AllDirectories)
                             .OrderBy(NormalizePath, StringComparer.OrdinalIgnoreCase)
                             .Select(BuildFileSummary)
                             .ToList();

        if (files.Count == 0)
        {
            Debug.LogError($"[Distill] No C# files found under: {SourceRoot}");
            return false;
        }

        var markdown = BuildMarkdown(files);
        var directory = Path.GetDirectoryName(OutputPath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(OutputPath, markdown, new UTF8Encoding(false));
        AssetDatabase.Refresh();
        return true;
    }

    private static FileSummary BuildFileSummary(string fullPath)
    {
        var normalizedPath = NormalizePath(fullPath);
        var text = File.ReadAllText(fullPath);
        var lines = SplitLines(text);
        var summary = new FileSummary
        {
            Path = normalizedPath,
            Directory = NormalizePath(Path.GetDirectoryName(normalizedPath) ?? SourceRoot),
            LineCount = lines.Length
        };

        foreach (var line in lines)
        {
            var typeMatch = TypeDeclarationRegex.Match(line);
            if (typeMatch.Success)
            {
                summary.Types.Add(new TypeSummary
                {
                    Kind = typeMatch.Groups[1].Value,
                    Name = typeMatch.Groups[2].Value,
                    Inherits = CleanInheritance(typeMatch.Groups[3].Value)
                });
            }

            var menuMatch = MenuItemRegex.Match(line);
            if (menuMatch.Success)
                summary.MenuItems.Add(menuMatch.Groups[1].Value.Trim());
        }

        return summary;
    }

    private static string BuildMarkdown(IReadOnlyList<FileSummary> files)
    {
        var sb = new StringBuilder(16384);
        var generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var totalLines = files.Sum(file => file.LineCount);
        var allTypes = files.SelectMany(file => file.Types.Select(type => new TypeIndexEntry(file.Path, type))).ToList();
        var menuItems = files.SelectMany(file => file.MenuItems.Select(menu => new MenuItemEntry(file.Path, menu))).ToList();

        sb.AppendLine("# Distilled Assets Script Code");
        sb.AppendLine();
        sb.AppendLine("> 自动生成文档。来源：`Tools/CardGame/Docs/Distill Assets Script Code`。");
        sb.AppendLine("> 本文档用于快速建立代码地图，具体行为仍以源码为准。");
        sb.AppendLine();
        sb.AppendLine("## Scan Info");
        sb.AppendLine();
        sb.AppendLine($"- Generated: `{generatedAt}`");
        sb.AppendLine($"- SourceRoot: `{SourceRoot}`");
        sb.AppendLine($"- FileCount: `{files.Count}`");
        sb.AppendLine($"- TotalLines: `{totalLines}`");
        sb.AppendLine($"- TypeDeclarations: `{allTypes.Count}`");
        sb.AppendLine($"- MenuItems: `{menuItems.Count}`");
        sb.AppendLine();

        AppendDirectoryOverview(sb, files);
        AppendMenuItems(sb, menuItems);
        AppendTypeIndex(sb, allTypes);
        AppendFileIndex(sb, files);
        AppendManualReviewNotes(sb);

        return sb.ToString();
    }

    private static void AppendDirectoryOverview(StringBuilder sb, IReadOnlyList<FileSummary> files)
    {
        sb.AppendLine("## Directory Overview");
        sb.AppendLine();
        sb.AppendLine("| Directory | Files | Lines | Types | Role Hint |");
        sb.AppendLine("| --- | ---: | ---: | ---: | --- |");

        foreach (var group in files.GroupBy(file => GetTopLevelDirectory(file.Path))
                                   .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            var fileCount = group.Count();
            var lineCount = group.Sum(file => file.LineCount);
            var typeCount = group.Sum(file => file.Types.Count);
            sb.AppendLine($"| `{EscapeMdCell(group.Key)}` | {fileCount} | {lineCount} | {typeCount} | {EscapeMdCell(GetRoleHint(group.Key))} |");
        }

        sb.AppendLine();
    }

    private static void AppendMenuItems(StringBuilder sb, IReadOnlyList<MenuItemEntry> menuItems)
    {
        sb.AppendLine("## Editor Menu Items");
        sb.AppendLine();
        if (menuItems.Count == 0)
        {
            sb.AppendLine("- No `MenuItem` declarations found.");
            sb.AppendLine();
            return;
        }

        sb.AppendLine("| Menu | File |");
        sb.AppendLine("| --- | --- |");
        foreach (var item in menuItems.OrderBy(item => item.Menu, StringComparer.OrdinalIgnoreCase))
            sb.AppendLine($"| `{EscapeMdCell(item.Menu)}` | `{EscapeMdCell(item.Path)}` |");

        sb.AppendLine();
    }

    private static void AppendTypeIndex(StringBuilder sb, IReadOnlyList<TypeIndexEntry> allTypes)
    {
        sb.AppendLine("## Type Index");
        sb.AppendLine();
        sb.AppendLine("| Type | Kind | Inherits / Implements | File |");
        sb.AppendLine("| --- | --- | --- | --- |");

        foreach (var item in allTypes.OrderBy(item => item.Type.Name, StringComparer.OrdinalIgnoreCase))
        {
            var inherits = string.IsNullOrWhiteSpace(item.Type.Inherits) ? "" : item.Type.Inherits;
            sb.AppendLine($"| `{EscapeMdCell(item.Type.Name)}` | {item.Type.Kind} | `{EscapeMdCell(inherits)}` | `{EscapeMdCell(item.Path)}` |");
        }

        sb.AppendLine();
    }

    private static void AppendFileIndex(StringBuilder sb, IReadOnlyList<FileSummary> files)
    {
        sb.AppendLine("## File Index");
        sb.AppendLine();

        foreach (var directoryGroup in files.GroupBy(file => file.Directory)
                                            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine($"### `{directoryGroup.Key}`");
            sb.AppendLine();
            sb.AppendLine("| File | Lines | Types | Menu Items |");
            sb.AppendLine("| --- | ---: | --- | --- |");

            foreach (var file in directoryGroup.OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase))
            {
                var types = file.Types.Count == 0
                                ? ""
                                : string.Join("<br>", file.Types.Select(type => $"{type.Kind} `{type.Name}`"));
                var menus = file.MenuItems.Count == 0
                                ? ""
                                : string.Join("<br>", file.MenuItems.Select(menu => $"`{EscapeMdCell(menu)}`"));
                sb.AppendLine($"| `{EscapeMdCell(Path.GetFileName(file.Path))}` | {file.LineCount} | {types} | {menus} |");
            }

            sb.AppendLine();
        }
    }

    private static void AppendManualReviewNotes(StringBuilder sb)
    {
        sb.AppendLine("## Manual Review Notes");
        sb.AppendLine();
        sb.AppendLine("- This document is structure-first and generated from source text.");
        sb.AppendLine("- Cross-system behavior, lifecycle order, and gameplay rules should be validated against `Assets/docs/project` and runtime tests.");
        sb.AppendLine("- Re-run the Distill command after meaningful changes under `Assets/Script`.");
        sb.AppendLine();
    }

    private static string[] SplitLines(string text)
    {
        return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    }

    private static string NormalizePath(string path)
    {
        return string.IsNullOrWhiteSpace(path) ? string.Empty : path.Replace('\\', '/');
    }

    private static string CleanInheritance(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        return raw.Trim().TrimEnd('{').Trim();
    }

    private static string GetTopLevelDirectory(string path)
    {
        var normalized = NormalizePath(path);
        var parts = normalized.Split('/');
        return parts.Length >= 3 ? $"{parts[0]}/{parts[1]}/{parts[2]}" : SourceRoot;
    }

    private static string GetRoleHint(string directory)
    {
        return directory switch
        {
            "Assets/Script/Editor" => "Unity Editor tools and batch entry points",
            "Assets/Script/Mono" => "Mono utility layer",
            "Assets/Script/OBJ" => "Scene objects, cards, dice, characters, UI panels",
            "Assets/Script/ScriptableObject" => "ScriptableObject data assets",
            "Assets/Script/System" => "Core gameplay, flow, data, rules, save, UI systems",
            "Assets/Script/Tool" => "Shared utility helpers and extensions",
            _ => "Unclassified script area"
        };
    }

    private static string EscapeMdCell(string value)
    {
        return string.IsNullOrEmpty(value) ? string.Empty : value.Replace("|", "\\|");
    }

    private sealed class FileSummary
    {
        public string Path { get; set; }
        public string Directory { get; set; }
        public int LineCount { get; set; }
        public List<TypeSummary> Types { get; } = new List<TypeSummary>();
        public List<string> MenuItems { get; } = new List<string>();
    }

    private sealed class TypeSummary
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public string Inherits { get; set; }
    }

    private sealed class TypeIndexEntry
    {
        public TypeIndexEntry(string path, TypeSummary type)
        {
            Path = path;
            Type = type;
        }

        public string Path { get; }
        public TypeSummary Type { get; }
    }

    private sealed class MenuItemEntry
    {
        public MenuItemEntry(string path, string menu)
        {
            Path = path;
            Menu = menu;
        }

        public string Path { get; }
        public string Menu { get; }
    }
}
#endif
