using System.Collections.Generic;
using System.Numerics;

namespace ZanLibrary.Formats.Container
{
    public struct ScrEntry 
    {
        public byte[] ModelData;
        public string Name;
        public Vector3 Translation;
        public Vector3 Rotation;
        public Vector3 Scale;

        public byte[] ExtraData;

        public ScrEntry(string Name, Vector3 Translation, Vector3 Rotation, Vector3 Scale, byte[] ExtraData, byte[] ModelData)
        {
            this.ModelData = ModelData;
            this.Name = Name;
            this.Translation = Translation;
            this.Rotation = Rotation;
            this.Scale = Scale;

            this.ExtraData = ExtraData;
        }

        public ScrEntry WithData(byte[] modelData) =>
                new ScrEntry(Name, Translation, Rotation, Scale, ExtraData, modelData);
    }

    public struct ScrLoadResult
    {
        public Endianness Endian;
        public ScrEntry[] Models;

        public short unknownHeaderVar;
    }


    public class ScrFile
    {
        public static ScrLoadResult Load(byte[] data, bool IsBigEndian = false)
        {
            ScrLoadResult Return = new ScrLoadResult();
            List<ScrEntry> Models = new List<ScrEntry>();

            BinReader reader = new BinReader(data, Endianness.Little);
            string magic = reader.ReadString(4);
            Return.unknownHeaderVar = reader.ReadInt16();

            uint modelCount = reader.ReadUInt16();
            uint modelStartOffset = reader.ReadUInt32();

            reader.Seek(modelStartOffset);

            uint[] modelRecordOffsets;

            modelRecordOffsets = reader.ReadUInt32Array(modelCount);

            List<uint> modelDataOffsets = new();

            for (uint i = 0; i < modelCount; i++)
            {
                reader.Seek(modelRecordOffsets[i]);
                modelDataOffsets.Add(reader.ReadUInt32());

                string name = reader.ReadString(64).Replace("\0", "");

                ScrEntry entry = new ScrEntry(name, 
                    new Vector3(reader.ReadFloat32(), reader.ReadFloat32(), reader.ReadFloat32()),
                    new Vector3(reader.ReadFloat32(), reader.ReadFloat32(), reader.ReadFloat32()),
                    new Vector3(reader.ReadFloat32(), reader.ReadFloat32(), reader.ReadFloat32()),
                    reader.ReadByteArray(36),
                    null);

                Models.Add(entry);
            }

            for (uint i = 0; i < modelCount; i++)
            {
                uint ofs = modelDataOffsets[(int)i];
                reader.Seek(ofs);

                uint dataSize = 0;
                if (i+1 < modelCount)
                {
                    dataSize = (modelRecordOffsets[(int)i + 1] - (uint)reader.Tell());
                }
                else
                {
                    dataSize = ((uint)reader.GetBufferLength() - (uint)reader.Tell());
                }


                Models[(int)i] = Models[(int)i].WithData(reader.ReadByteArray(dataSize)); // I hate ambigous pass-by-reference, porting zanlibrary to C++ after this
            }

            Return.Models = [.. Models];
            return Return;
        }

    }
}
