using System;

namespace RIoT2.Core.Models
{
    /// <summary>
    /// A file in a node's documents folder (Core 2.5.0): what <c>GET /api/node/documents</c> lists, and the orchestrator
    /// passes on. Devices write reports there; <see cref="Utils.NodeDocuments"/> checks the names.
    /// </summary>
    public class NodeDocument
    {
        /// <summary>The file name, which the download route takes.</summary>
        public string Name { get; set; }

        /// <summary>The size in bytes.</summary>
        public long Size { get; set; }

        /// <summary>When the file was last written.</summary>
        public DateTimeOffset Modified { get; set; }

        /// <summary>The media type the download is sent with, from the file name's extension.</summary>
        public string ContentType { get; set; }
    }
}
