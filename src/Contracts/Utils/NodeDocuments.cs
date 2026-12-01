using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RIoT2.Core.Models;

namespace RIoT2.Core.Utils
{
    /// <summary>
    /// A node's documents folder (Core 2.5.0): files that devices write, such as reports, which the node serves at
    /// <see cref="Constants.ApiNodeDocumentsUrl"/> and the Messaging device can attach to mail. A document is a plain
    /// file name in one folder: no sub-folders, and the same rules on Windows and Linux.
    /// </summary>
    public static class NodeDocuments
    {
        /// <summary>The folder, relative to the node's working directory (<c>/app</c> in the image, on its data volume).</summary>
        public const string Folder = "Data/documents";

        /// <summary>The longest name.</summary>
        public const int MaxNameLength = 128;

        private static readonly Dictionary<string, string> ContentTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".csv"] = "text/csv",
            [".pdf"] = "application/pdf",
            [".json"] = "application/json",
            [".txt"] = "text/plain",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png"
        };

        /// <summary>
        /// Whether <paramref name="name"/> is a document name: 1-128 ASCII letters, digits, <c>.</c>, <c>_</c> or
        /// <c>-</c>, starting with a letter or digit, without <c>..</c>. <c>/</c>, <c>\</c> and <c>:</c> are refused on
        /// every OS.
        /// </summary>
        public static bool IsValidName(string? name)
        {
            if (string.IsNullOrEmpty(name) || name!.Length > MaxNameLength || !IsLetterOrDigit(name[0]))
                return false;
            if (name.IndexOf("..", StringComparison.Ordinal) >= 0)
                return false;
            return name.All(c => IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-');
        }

        /// <summary>The full path of document <paramref name="name"/> in <paramref name="folder"/>; throws for a name that isn't valid.</summary>
        public static string GetPath(string folder, string name)
        {
            if (!IsValidName(name))
                throw new ArgumentException($"'{name}' is not a document name: use letters, digits, '.', '_' and '-'.", nameof(name));
            var root = Path.GetFullPath(folder);
            var path = Path.GetFullPath(Path.Combine(root, name));
            if (!string.Equals(Path.GetDirectoryName(path), root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.Ordinal))
                throw new ArgumentException($"'{name}' is not a document name.", nameof(name));
            return path;
        }

        /// <summary>The media type of a document, from its extension; <c>application/octet-stream</c> for others.</summary>
        public static string GetContentType(string name)
        {
            var extension = Path.GetExtension(name ?? "");
            return extension.Length > 0 && ContentTypes.TryGetValue(extension, out var type) ? type : "application/octet-stream";
        }

        /// <summary>The documents in <paramref name="folder"/> with valid names, newest first; none when it doesn't exist.</summary>
        public static List<NodeDocument> List(string folder)
        {
            var directory = new DirectoryInfo(folder);
            if (!directory.Exists)
                return new List<NodeDocument>();
            return directory.EnumerateFiles()
                .Where(f => IsValidName(f.Name))
                .Select(f => new NodeDocument
                {
                    Name = f.Name,
                    Size = f.Length,
                    Modified = new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero),
                    ContentType = GetContentType(f.Name)
                })
                .OrderByDescending(d => d.Modified)
                .ThenBy(d => d.Name, StringComparer.Ordinal)
                .ToList();
        }

        private static bool IsLetterOrDigit(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
    }
}
