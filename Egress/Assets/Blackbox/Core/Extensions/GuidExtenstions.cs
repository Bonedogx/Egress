using System;
using Blackbox.Core.Serialization;

namespace Blackbox.Core.Extensions {
    public static class GuidExtensions {
        /// <summary>
        /// Conversion helpers between .NET's built-in <see cref="Guid"> and the project's
        /// Unity-serializable <see cref="SerializableGuid"> representation. Needed because System.Guid itself isn't
        /// natively serializable by Unity - SerializableGuid stores the same 128 bits as four uints instead
        /// </summary>
        /// <param name="systemGuid">The Guid to convert.</param>
        /// <returns>An equivalent SerialiableGuid preserving the same underlying byte value.</returns>
        public static SerializableGuid ToSerializableGuid(this Guid systemGuid) {
            byte[] bytes = systemGuid.ToByteArray();
            return new SerializableGuid(
                BitConverter.ToUInt32(bytes, 0),
                BitConverter.ToUInt32(bytes, 4),
                BitConverter.ToUInt32(bytes, 8),
                BitConverter.ToUInt32(bytes, 12)
            );
        }
        
        /// <summary>
        /// Converts a <see cref="SerializableGuid"/>> back into a standard .NET <see cref="Guid"/>
        /// by recombining its four uint parts into a 16-byte buffer.
        /// </summary>
        /// <param name="serializableGuid">The SerializableGuid to convert.</param>
        /// <returns>An equivalent System.Guid preserving the same underlying byte value.</returns>
        public static Guid ToSystemGuid(this SerializableGuid serializableGuid) {
            byte[] bytes = new byte[16];
            Buffer.BlockCopy(BitConverter.GetBytes(serializableGuid.Part1), 0, bytes, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(serializableGuid.Part2), 0, bytes, 4, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(serializableGuid.Part3), 0, bytes, 8, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(serializableGuid.Part4), 0, bytes, 12, 4);
            return new Guid(bytes);
        }
    }
}