using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace Visualizer
{
    internal static class YouTubeHost
    {
        private const int MaxMessage = 8192;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        private static int Main()
        {
            using (var signal = new YouTubeSignal())
                return Run(Console.OpenStandardInput(), signal);
        }

        // The extension sends one-way messages. Keep stdout reserved for the
        // native messaging protocol and never log a payload on errors.
        internal static int Run(Stream input, YouTubeSignal signal)
        {
            return Run(input, signal.Publish);
        }

        internal static int Run(Stream input, Func<YouTubeFrame, bool> publish)
        {
            try
            {
                using (var reader = new BinaryReader(input, Utf8, true))
                {
                    while (true)
                    {
                        byte[] header = reader.ReadBytes(4);
                        if (header.Length == 0) return 0;
                        if (header.Length != 4) return 1;
                        int length = header[0] | header[1] << 8 | header[2] << 16 | header[3] << 24;
                        if (length < 2 || length > MaxMessage) return 1;
                        byte[] packet = reader.ReadBytes(length);
                        if (packet.Length != length || !publish(Parse(packet))) return 1;
                    }
                }
            }
            catch (Exception) { return 1; }
            finally { publish(new YouTubeFrame()); }
        }

        // Read the five primitive JSON properties without type coercion or
        // runtime object construction. Reject extra, missing and repeated keys.
        internal static YouTubeFrame Parse(byte[] packet)
        {
            if (packet.Length < 2 || packet.Length > MaxMessage) throw new InvalidDataException();
            Utf8.GetCharCount(packet);
            var quotas = new XmlDictionaryReaderQuotas { MaxDepth = 3, MaxStringContentLength = MaxMessage };
            using (var reader = JsonReaderWriterFactory.CreateJsonReader(packet, 0, packet.Length, Utf8, quotas, null))
            {
                if (reader.MoveToContent() != XmlNodeType.Element || reader.GetAttribute("type") != "object" ||
                    reader.AttributeCount != 1) throw new InvalidDataException();
                reader.ReadStartElement();
                var frame = new YouTubeFrame();
                int fields = 0;
                while (reader.MoveToContent() == XmlNodeType.Element)
                {
                    string key = reader.LocalName;
                    int bit = key == "title" ? 1 : key == "browser" ? 2 : key == "evidence" ? 4 :
                        key == "duration" ? 8 : key == "position" ? 16 : 0;
                    if (bit == 0 || (fields & bit) != 0 || reader.AttributeCount != 1 ||
                        reader.GetAttribute("type") != (bit <= 4 ? "string" : "number"))
                        throw new InvalidDataException();
                    fields |= bit;
                    switch (key)
                    {
                        case "title": frame.Title = reader.ReadElementContentAsString(); break;
                        case "browser": frame.Browser = reader.ReadElementContentAsString(); break;
                        case "evidence": frame.Evidence = reader.ReadElementContentAsString(); break;
                        case "duration": frame.Duration = reader.ReadElementContentAsDouble(); break;
                        case "position": frame.Position = reader.ReadElementContentAsDouble(); break;
                    }
                }
                reader.ReadEndElement();
                if (reader.MoveToContent() != XmlNodeType.None) throw new InvalidDataException();
                if (fields == 0) return frame;
                if (fields != 31 || !frame.Valid()) throw new InvalidDataException();
                frame.Title = frame.Title.Trim();
                frame.Active = true;
                return frame;
            }
        }
    }
}
