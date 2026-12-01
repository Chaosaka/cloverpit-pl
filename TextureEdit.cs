using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

namespace CloverPit.Polish
{
    public sealed partial class Locale
    {
        private sealed class MaterialBinding
        {
            public readonly Material Material;
            public readonly int Property;
            public readonly Texture Original;
            public readonly Texture2D Polish;

            public MaterialBinding(Material material, int property, Texture original, Texture2D polish)
            {
                Material = material;
                Property = property;
                Original = original;
                Polish = polish;
            }
        }

        private sealed class TextureEdit
        {
            private readonly int width;
            private readonly int height;
            private readonly int format;
            private readonly int mips;
            private readonly int length;
            private readonly string streamName;
            private readonly long streamOffset;
            private readonly byte[] hash;
            private readonly KeyValuePair<int, byte[]>[] edits;
            private bool reported;

            public string Name { get; private set; }

            public TextureEdit(BinaryReader reader)
            {
                Name = reader.ReadString();
                width = reader.ReadInt32();
                height = reader.ReadInt32();
                format = reader.ReadInt32();
                mips = reader.ReadInt32();
                length = reader.ReadInt32();
                streamName = reader.ReadString();
                streamOffset = reader.ReadInt64();
                hash = reader.ReadBytes(32);
                edits = new KeyValuePair<int, byte[]>[reader.ReadInt32()];
                for (int i = 0; i < edits.Length; i++)
                {
                    int offset = reader.ReadInt32();
                    int size = reader.ReadInt32();
                    byte[] pixels = reader.ReadBytes(size);
                    if (offset < 0 || offset > length - size || pixels.Length != size)
                        throw new InvalidDataException("Invalid texture edit for " + Name);
                    edits[i] = new KeyValuePair<int, byte[]>(offset, pixels);
                }
            }

            public Texture2D CreateVariant(Texture2D original)
            {
                if (original.width != width || original.height != height || (int)original.format != format ||
                    original.mipmapCount != mips)
                    return null;
                byte[] pixels;
                try
                {
                    using (var stream = File.OpenRead(Path.Combine(Application.dataPath, streamName)))
                    using (var reader = new BinaryReader(stream))
                    {
                        stream.Position = streamOffset;
                        pixels = reader.ReadBytes(length);
                    }
                }
                catch (IOException error)
                {
                    Report(error.Message);
                    return null;
                }
                using (var sha = SHA256.Create())
                {
                    if (pixels.Length != length || !sha.ComputeHash(pixels).SequenceEqual(hash))
                    {
                        Report("original pixels did not match");
                        return null;
                    }
                }
                foreach (var edit in edits)
                    Buffer.BlockCopy(edit.Value, 0, pixels, edit.Key, edit.Value.Length);
                var variant = new Texture2D(width, height, (TextureFormat)format, mips, !original.isDataSRGB)
                {
                    name = Name + " [pl]",
                    filterMode = original.filterMode,
                    anisoLevel = original.anisoLevel,
                    mipMapBias = original.mipMapBias,
                    wrapModeU = original.wrapModeU,
                    wrapModeV = original.wrapModeV,
                };
                variant.LoadRawTextureData(pixels);
                variant.Apply(false, false);
                return variant;
            }

            private void Report(string message)
            {
                if (reported)
                    return;
                reported = true;
                Debug.LogWarning("[CloverPit Polish] " + Name + " " + message);
            }
        }
    }
}
