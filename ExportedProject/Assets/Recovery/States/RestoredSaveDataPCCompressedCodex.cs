using System;
using System.IO;
using System.Reflection;
using Core.Platform;
using Core.Platform.PC;
using Core.Serialization;
using Core.Sim;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveDataPCCompressedCodex
    {
        private const string TargetType = "Core.Platform.PC.SaveDataPC";

        private static T ReadVersionField<T>(string name)
        {
            // Native code loads these static readonly fields at each use.
            return (T)typeof(SerializationVersion).GetField(name, BindingFlags.Public | BindingFlags.Static).GetValue(null);
        }

        [Restores(TargetType, "SaveAsync")]
        public static void SaveAsync(SaveDataPC self, string filename, TownProfileInfo profile,
            byte[] metadata, byte[] saveData, int saveLength, byte[] icon,
            Action<bool> onFailed, Action onSuccess)
        {
            bool success = false;
            try
            {
                string path = RestoredSaveDataPCGenericCodex.GetFullPath(self, filename, profile);
                Directory.CreateDirectory(path.Substring(0, path.LastIndexOf('/')));
                int capacity = lz4.GetMaxCompressedSize(saveLength, 3);
                if (SaveDataPC.__f_s_compressScratch() == null || SaveDataPC.__f_s_compressScratch().Length < capacity)
                {
                    SaveDataPC.__f_s_compressScratch() = new byte[capacity];
                }

                int compressedLength = lz4.Compress(saveData, saveLength, SaveDataPC.__f_s_compressScratch(), 3);
                if (compressedLength <= 0)
                {
                    throw new Exception(string.Format("lz4 compression failed ({0}) uncompressed size:{1}", compressedLength, saveLength));
                }

                using (var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, 4096, FileOptions.None))
                using (var writer = new BinaryWriter(stream))
                {
                    writer.Write(ReadVersionField<string>(nameof(SerializationVersion.MagicSignature)));
                    writer.Write((int)ReadVersionField<SerializationVersion.MasterVersion>(nameof(SerializationVersion.LatestMasterVersion)));
                    writer.Write(metadata == null ? 0 : metadata.Length);
                    if (metadata != null)
                    {
                        writer.Write(metadata);
                    }

                    writer.Write(0);
                    writer.Write(SimThreadSafeVars.ApplicationVersion);
                    writer.Write(icon == null ? 0 : icon.Length);
                    if (icon != null && icon.Length > 0)
                    {
                        writer.Write(icon);
                    }

                    writer.Write(compressedLength);
                    writer.Write(SaveDataPC.__f_s_compressScratch(), 0, compressedLength);
                    writer.Write(ReadVersionField<string>(nameof(SerializationVersion.MagicSignature)));
                    success = true;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }

            if (success)
            {
                onSuccess?.Invoke();
            }
            else
            {
                onFailed?.Invoke(true);
            }
        }

        [Restores(TargetType, "LoadAsync")]
        public static void LoadAsync(SaveDataPC self, string filename, TownProfileInfo profile,
            Action<SaveErrorCode> onFailed, Action<byte[], byte[], Texture2D> onSuccess)
        {
            string path = RestoredSaveDataPCGenericCodex.GetFullPath(self, filename, profile);
            if (!File.Exists(path))
            {
                onFailed?.Invoke(SaveErrorCode.Error_File_Not_Found);
                return;
            }

            byte[] saveData = null;
            byte[] metadata = null;
            Texture2D icon = null;
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read, 4096, FileOptions.None))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadString() == ReadVersionField<string>(nameof(SerializationVersion.MagicSignature)))
                    {
                        int version = reader.ReadInt32();
                        SerializationManager.Instance.SetReadVersion(version);
                        int metadataLength = reader.ReadInt32();
                        if (metadataLength > 0)
                        {
                            metadata = reader.ReadBytes(metadataLength);
                        }

                        int releaseMode = 0;
                        string buildVersion = string.Empty;
                        if (version >= 23)
                        {
                            releaseMode = reader.ReadInt32();
                            buildVersion = reader.ReadString();
                        }

                        SerializationManager.Instance.SetReadReleaseMode(releaseMode);
                        SerializationManager.Instance.SetBuildVersion(buildVersion);
                        if (SerializationVersion.IsValidVersion(version, releaseMode))
                        {
                            int iconLength = reader.ReadInt32();
                            if (iconLength > 0)
                            {
                                byte[] image = reader.ReadBytes(iconLength);
                                icon = new Texture2D(2, 2, TextureFormat.RGB24, false);
                                ImageConversion.LoadImage(icon, image);
                            }

                            int payloadLength = reader.ReadInt32();
                            saveData = reader.ReadBytes(payloadLength);
                            if (version >= 84)
                            {
                                saveData = lz4.Decompress_Alloc(saveData, payloadLength);
                            }
                        }
                    }
                }
            }
            catch
            {
                // The native catch is silent and preserves already assigned locals.
            }

            if (saveData != null)
            {
                onSuccess?.Invoke(metadata, saveData, icon);
            }
            else
            {
                onFailed?.Invoke((SaveErrorCode)4);
            }
        }
    }
}
