using System.Text.Json;

namespace iTerminal.Application.Formats.Sbom;

/// <summary>
/// The summary the F3 viewer puts above the text of a software bill of materials (SBOM): a CycloneDX JSON document
/// (<c>.cdx.json</c>, <c>.bom.json</c>), an SPDX JSON document (<c>.spdx.json</c>) or an SPDX tag-value file
/// (<c>.spdx</c>). It lists the document, its tool and its subject, and then the components or packages with their
/// versions, licences and identifiers. It reads what the document records and checks nothing.
/// </summary>
public static class SbomSummary
{
    private const int MaxListed = 50;

    /// <summary>True when the file name is one of the SBOM names the summary applies to.</summary>
    public static bool Applies(string fileName)
    {
        string name = fileName.ToLowerInvariant();
        return name.EndsWith(".cdx.json", StringComparison.Ordinal)
            || name.EndsWith(".bom.json", StringComparison.Ordinal)
            || name.EndsWith(".spdx.json", StringComparison.Ordinal)
            || name.EndsWith(".spdx", StringComparison.Ordinal);
    }

    /// <summary>
    /// The summary lines for the document text. Throws <see cref="FormatException"/> when the text is neither a
    /// CycloneDX nor an SPDX document.
    /// </summary>
    public static IReadOnlyList<string> Summarize(string text)
    {
        string trimmed = text.TrimStart('﻿', ' ', '\t', '\r', '\n');
        if (trimmed.StartsWith('{'))
        {
            return Json(trimmed);
        }

        if (trimmed.StartsWith("SPDXVersion:", StringComparison.Ordinal))
        {
            return TagValue(trimmed);
        }

        throw new FormatException("the text is not a CycloneDX or SPDX document");
    }

    private static IReadOnlyList<string> Json(string text)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException exception)
        {
            throw new FormatException("the JSON does not parse", exception);
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException("the JSON is not an object");
            }

            if (root.TryGetProperty("bomFormat", out JsonElement format) && format.ValueKind == JsonValueKind.String && format.GetString() == "CycloneDX")
            {
                return CycloneDx(root);
            }

            if (root.TryGetProperty("spdxVersion", out JsonElement _))
            {
                return SpdxJson(root);
            }
        }

        throw new FormatException("the JSON has neither a bomFormat nor an spdxVersion");
    }

    private static IReadOnlyList<string> CycloneDx(JsonElement root)
    {
        var lines = new List<string>
        {
            "Format: CycloneDX " + Text(root, "specVersion"),
            "Serial number: " + Text(root, "serialNumber"),
        };

        if (root.TryGetProperty("metadata", out JsonElement metadata) && metadata.ValueKind == JsonValueKind.Object)
        {
            lines.Add("Created: " + Text(metadata, "timestamp"));
            lines.Add("Tools: " + ToolNames(metadata));
            if (metadata.TryGetProperty("component", out JsonElement subject) && subject.ValueKind == JsonValueKind.Object)
            {
                lines.Add("Subject: " + ComponentLine(subject));
            }
        }

        IReadOnlyList<JsonElement> components = Array(root, "components");
        lines.Add("Components: " + components.Count);
        foreach (JsonElement component in components.Take(MaxListed))
        {
            lines.Add("  " + ComponentLine(component));
        }

        if (components.Count > MaxListed)
        {
            lines.Add($"  ... and {components.Count - MaxListed} more");
        }

        lines.Add("Dependencies: " + Array(root, "dependencies").Count);
        lines.Add("Vulnerabilities: " + Array(root, "vulnerabilities").Count);
        return lines;
    }

    private static string ComponentLine(JsonElement component)
    {
        string name = Text(component, "name");
        string version = Text(component, "version");
        string type = Text(component, "type");
        string licences = Licences(component);
        string purl = Text(component, "purl");
        string text = (version.Length > 0 ? name + " " + version : name) + (type.Length > 0 ? " (" + type + ")" : string.Empty);
        if (licences.Length > 0)
        {
            text += ", licence " + licences;
        }

        if (purl.Length > 0)
        {
            text += ", " + purl;
        }

        return text;
    }

    private static IReadOnlyList<string> SpdxJson(JsonElement root)
    {
        var lines = new List<string>
        {
            "Format: SPDX " + Text(root, "spdxVersion"),
            "Document: " + Text(root, "name"),
            "Namespace: " + Text(root, "documentNamespace"),
        };

        if (root.TryGetProperty("creationInfo", out JsonElement creation) && creation.ValueKind == JsonValueKind.Object)
        {
            lines.Add("Created: " + Text(creation, "created"));
            lines.Add("Creators: " + Strings(creation, "creators"));
        }

        IReadOnlyList<JsonElement> packages = Array(root, "packages");
        lines.Add("Packages: " + packages.Count);
        foreach (JsonElement package in packages.Take(MaxListed))
        {
            string version = Text(package, "versionInfo");
            string name = Text(package, "name");
            string licence = Text(package, "licenseConcluded");
            if (licence.Length == 0 || licence == "NOASSERTION")
            {
                licence = Text(package, "licenseDeclared");
            }

            string text = (version.Length > 0 ? name + " " + version : name);
            if (licence.Length > 0)
            {
                text += ", licence " + licence;
            }

            lines.Add("  " + text);
        }

        if (packages.Count > MaxListed)
        {
            lines.Add($"  ... and {packages.Count - MaxListed} more");
        }

        lines.Add("Files: " + Array(root, "files").Count);
        lines.Add("Relationships: " + Array(root, "relationships").Count);
        return lines;
    }

    private static IReadOnlyList<string> TagValue(string text)
    {
        var lines = new List<string>();
        var packages = new List<string>();
        string document = string.Empty;
        string version = string.Empty;
        string created = string.Empty;
        int files = 0;
        int relationships = 0;
        string? currentPackage = null;
        string? currentVersion = null;
        string? currentLicence = null;

        void FlushPackage()
        {
            if (currentPackage is null)
            {
                return;
            }

            string entry = currentVersion is null ? currentPackage : currentPackage + " " + currentVersion;
            packages.Add(currentLicence is null || currentLicence == "NOASSERTION" ? entry : entry + ", licence " + currentLicence);
            currentPackage = null;
            currentVersion = null;
            currentLicence = null;
        }

        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            int colon = line.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            string key = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            switch (key)
            {
                case "SPDXVersion":
                    version = value;
                    break;
                case "DocumentName":
                    document = value;
                    break;
                case "Created":
                    created = value;
                    break;
                case "PackageName":
                    FlushPackage();
                    currentPackage = value;
                    break;
                case "PackageVersion":
                    currentVersion = value;
                    break;
                case "PackageLicenseConcluded":
                case "PackageLicenseDeclared":
                    currentLicence ??= value;
                    break;
                case "FileName":
                    files++;
                    break;
                case "Relationship":
                    relationships++;
                    break;
            }
        }

        FlushPackage();
        lines.Add("Format: SPDX " + version + " (tag-value)");
        lines.Add("Document: " + document);
        lines.Add("Created: " + created);
        lines.Add("Packages: " + packages.Count);
        foreach (string package in packages.Take(MaxListed))
        {
            lines.Add("  " + package);
        }

        if (packages.Count > MaxListed)
        {
            lines.Add($"  ... and {packages.Count - MaxListed} more");
        }

        lines.Add("Files: " + files);
        lines.Add("Relationships: " + relationships);
        return lines;
    }

    private static string ToolNames(JsonElement metadata)
    {
        if (!metadata.TryGetProperty("tools", out JsonElement tools))
        {
            return string.Empty;
        }

        // CycloneDX 1.4 and later list tools as components; earlier versions list them as objects.
        IEnumerable<JsonElement> items = tools.ValueKind == JsonValueKind.Array ? tools.EnumerateArray() : [];
        var names = new List<string>();
        foreach (JsonElement tool in items)
        {
            string name = Text(tool, "name");
            string version = Text(tool, "version");
            names.Add(version.Length > 0 ? name + " " + version : name);
        }

        return string.Join(", ", names.Where(name => name.Length > 0));
    }

    private static string Licences(JsonElement component)
    {
        if (!component.TryGetProperty("licenses", out JsonElement licences) || licences.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var names = new List<string>();
        foreach (JsonElement entry in licences.EnumerateArray())
        {
            if (entry.TryGetProperty("license", out JsonElement license))
            {
                string id = Text(license, "id");
                names.Add(id.Length > 0 ? id : Text(license, "name"));
            }
            else if (entry.TryGetProperty("expression", out JsonElement expression) && expression.ValueKind == JsonValueKind.String)
            {
                names.Add(expression.GetString()!);
            }
        }

        return string.Join(" AND ", names.Where(name => name.Length > 0));
    }

    private static IReadOnlyList<JsonElement> Array(JsonElement parent, string property) =>
        parent.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().ToList()
            : [];

    private static string Text(JsonElement parent, string property)
    {
        if (!parent.TryGetProperty(property, out JsonElement value))
        {
            return string.Empty;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Number => value.GetRawText(),
            _ => string.Empty,
        };
    }

    private static string Strings(JsonElement parent, string property)
    {
        if (!parent.TryGetProperty(property, out JsonElement value) || value.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        return string.Join(", ", value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()));
    }
}
